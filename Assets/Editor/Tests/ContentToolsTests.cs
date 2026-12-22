using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ContentToolsTests
{
    // 测试程序集不能直接引用 Assembly-CSharp-Editor，反射只用于跨程序集入口。
    private static Type EditorType(string name) => Type.GetType(name + ", Assembly-CSharp-Editor", true);

    private static JObject Execute(string tool, string action, object request, string digest = "")
    {
        var method = EditorType(tool).GetMethod("Execute", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        try
        {
            var result = method.Invoke(null, new object[] { action, JObject.FromObject(request), digest });
            return JObject.FromObject(result);
        }
        catch (TargetInvocationException error) when (error.InnerException != null)
        {
            throw error.InnerException;
        }
    }

    private static object Dialog(string key, bool close = true) => new
    {
        key, title = "提示", body = "下一波",
        buttons = new[] { new { key = "Back", label = "返回", close } }
    };

    private static object Patch(string id, object values) => new
    {
        changes = new[] { new { type = "PowerCard", id, set = values } }
    };

    [Test]
    public void InspectPausePanelReadsProjectRegistrationWithoutOpeningScene()
    {
        var scene = SceneManager.GetActiveScene();
        bool dirty = scene.isDirty;
        var result = Execute("PanelTools", "inspect", new { key = "PausePanel" });
        Assert.That(result["panels"][0]["component"].Value<string>(), Is.EqualTo("PausePanel"));
        Assert.That(result["panels"][0]["buttonCount"].Value<int>(), Is.GreaterThan(0));
        Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene));
        Assert.That(scene.isDirty, Is.EqualTo(dirty));
    }

    [Test]
    public void GeneratedPanelRegistrationExtendsClientRegistry()
    {
        var method = EditorType("PanelTools").GetMethod("RegistryCode", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null);
        var source = (string)method.Invoke(null, new object[] { new[] { "TrialPanel" } });
        Assert.That(source, Does.Contain("public static partial class UIConst"));
        Assert.That(source, Does.Contain("public static partial class PanelRegistry"));
        Assert.That(source, Does.Contain("static partial void RegisterGeneratedPanels(Dictionary<string, string> paths)"));
        Assert.That(source, Does.Contain("paths.Add(UIConst.TrialPanel, \"Generated/TrialPanel\");"));
        Assert.That(source, Does.Not.Contain("class UIManager"));
    }

    [Test]
    public void DialogPlanIsReadOnlyAndApplyBindsExactRequest()
    {
        string key = "Trial" + Guid.NewGuid().ToString("N") + "Panel";
        var request = new { panels = new[] { Dialog(key) } };
        var plan = Execute("PanelTools", "plan", request);
        string path = plan["plan"]["prefabs"][0].Value<string>();
        Assert.That(path, Is.EqualTo("Assets/Resources/Prefabs/Panel/Generated/" + key + ".prefab"));
        Assert.That(plan["plan"].Value<string>("registry"), Is.EqualTo("Assets/Scripts/Client/UI/Registry/GeneratedPanelRegistry.cs"));
        Assert.That(plan.Value<bool>("applied"), Is.False);
        Assert.That(File.Exists(path), Is.False);
        var changed = new { panels = new[] { Dialog("Other" + key) } };
        Assert.Throws<InvalidOperationException>(() =>
            Execute("PanelTools", "apply", changed, plan.Value<string>("digest")));
        Assert.That(File.Exists(path), Is.False);
    }

    [TestCase("../InjectedPanel")]
    [TestCase("PausePanel")]
    [TestCase("Bad-KeyPanel")]
    [TestCase("DialogPanel\n")]
    public void InvalidPanelKeysAreRejected(string key)
    {
        Assert.Throws<InvalidOperationException>(() =>
            Execute("PanelTools", "plan", new { panels = new[] { Dialog(key) } }));
    }

    [Test]
    public void DialogRequiresExitAndUniqueKeys()
    {
        Assert.Throws<InvalidOperationException>(() => Execute("PanelTools", "plan",
            new { panels = new[] { Dialog("TestExitPanel", false) } }));
        Assert.Throws<InvalidOperationException>(() => Execute("PanelTools", "plan",
            new { panels = new[] { Dialog("FirstTrialPanel"), Dialog("FirstTrialPanel") } }));
    }

    [Test]
    public void GeneratedTemplateBindsButtonsAndLabelsInPreview()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var tool = EditorType("PanelTools");
            string fontPath = (string)tool.GetField("Font", BindingFlags.NonPublic | BindingFlags.Static)
                .GetRawConstantValue();
            var build = tool.GetMethod("Build", BindingFlags.Static | BindingFlags.NonPublic);
            var panel = (GameObject)build.Invoke(null, new object[]
            {
                scene, AssetDatabase.LoadMainAssetAtPath(fontPath), JObject.FromObject(Dialog("TrialPreviewPanel"))
            });
            Assert.That(panel.scene, Is.EqualTo(scene));
            using var props = new SerializedObject(panel.GetComponent("GeneratedDialogPanel"));
            Assert.That(props.FindProperty("titleText").objectReferenceValue.name, Is.EqualTo("Title"));
            Assert.That(props.FindProperty("bodyText").objectReferenceValue.name, Is.EqualTo("Body"));
            var choice = props.FindProperty("choices").GetArrayElementAtIndex(0);
            Assert.That(choice.FindPropertyRelative("key").stringValue, Is.EqualTo("Back"));
            Assert.That(choice.FindPropertyRelative("button").objectReferenceValue.name, Is.EqualTo("Back"));
            Assert.That(choice.FindPropertyRelative("close").boolValue, Is.True);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void DataQueryAndPlanDoNotModifyRegisteredCard()
    {
        var filter = new { type = "PowerCard", id = "power" };
        var before = Execute("GameDataTools", "query", filter)["rows"][0];
        Assert.That(before.Value<bool>("registered"), Is.True);
        var request = Patch("power", new { damageBonus = before["values"].Value<float>("damageBonus") + .05f });
        var plan = Execute("GameDataTools", "plan", request);
        Assert.That(plan["plan"][0]["before"]["damageBonus"], Is.EqualTo(before["values"]["damageBonus"]));
        Assert.That(plan.Value<string>("digest").Length, Is.EqualTo(64));
        Assert.Throws<InvalidOperationException>(() => Execute("GameDataTools", "apply", request, "stale"));
        Assert.That(JToken.DeepEquals(Execute("GameDataTools", "query", filter)["rows"][0], before), Is.True);
    }

    [Test]
    public void DataRejectsUnlistedFieldsInvalidNumbersAndDuplicateIds()
    {
        foreach (object patch in new object[] { new { id = "renamed" }, new { damageBonus = -1 },
                     new { damageBonus = "NaN" }, new { runtimePrefab = "../outside" } })
            Assert.Throws<InvalidOperationException>(() => Execute("GameDataTools", "plan", Patch("power", patch)));
        var entry = new { type = "PowerCard", id = "power", cloneFrom = "power", set = new { damageBonus = 1 } };
        Assert.Throws<InvalidOperationException>(() => Execute("GameDataTools", "plan", new { changes = new[] { entry } }));
        var clone = new { type = "PowerCard", id = "trial_unique", cloneFrom = "power", set = new { damageBonus = 1 } };
        Assert.Throws<InvalidOperationException>(() =>
            Execute("GameDataTools", "plan", new { changes = new[] { clone, clone } }));
    }

    [Test]
    public void ComparisonBindsBothColumnsAndRejectsHalfAPair()
    {
        var panel = JObject.FromObject(Dialog("Pair" + Guid.NewGuid().ToString("N") + "Panel"));
        var columns = new JArray(new JObject { ["heading"] = "A", ["body"] = "100" });
        panel["columns"] = columns;
        var rejected = Assert.Throws<InvalidOperationException>(() => Execute("PanelTools", "plan", new { panels = new[] { panel } }));
        Assert.That(rejected.Message, Does.Contain("two columns"));
        columns.Add(new JObject { ["heading"] = "B", ["body"] = "80" });
        Execute("PanelTools", "plan", new { panels = new[] { panel } });
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var tool = EditorType("PanelTools");
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            string path = (string)tool.GetField("Font", flags).GetRawConstantValue();
            var root = (GameObject)tool.GetMethod("Build", flags).Invoke(null,
                new object[] { scene, AssetDatabase.LoadMainAssetAtPath(path), panel });
            var view = root.GetComponent("GeneratedDialogPanel");
            using var fields = new SerializedObject(view);
            var slots = fields.FindProperty("columns");
            Assert.That(slots.arraySize, Is.EqualTo(2));
            view.GetType().GetMethod("SetColumn").Invoke(view, new object[] { 1, "C", "90" });
            for (int i = 0; i < 2; i++)
            {
                var slot = slots.GetArrayElementAtIndex(i);
                var value = slot.FindPropertyRelative("body").objectReferenceValue;
                var heading = slot.FindPropertyRelative("heading").objectReferenceValue;
                Assert.That(value.GetType().GetProperty("text").GetValue(value), Is.EqualTo(i == 0 ? "100" : "90"));
                Assert.That(heading.GetType().GetProperty("text").GetValue(heading), Is.EqualTo(i == 0 ? "A" : "C"));
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void SkinPlanPreservesBindingsAndAlpha()
    {
        var filter = new { key = "PausePanel" };
        var panel = Execute("PanelTools", "inspect", filter)["panels"][0];
        var image = panel["details"]["images"].First();
        string old = image.Value<string>("color");
        string next = old.StartsWith("#F3B157") ? "#14559C" : "#F3B157";
        var request = new { skin = new { filter.key, changes = new[] { new { path = image.Value<string>("path"), color = next } } } };
        var plan = Execute("PanelTools", "plan", request);
        var edit = plan["plan"]["changes"][0];
        Assert.That(edit["before"].Value<string>("color"), Is.EqualTo(old));
        Assert.That(edit["after"].Value<string>("color"), Is.EqualTo(next + old.Substring(7)));
        Assert.That(JToken.DeepEquals(panel, Execute("PanelTools", "inspect", filter)["panels"][0]), Is.True);
    }

    [Test]
    public void SkinRejectsArbitraryFieldsOrUnknownNodes()
    {
        foreach (var change in new object[] { new { path = ".", text = "edit" },
            new { path = "Unknown/Node", color = "#100000" }, new { path = ".", color = "invalid" },
            new { path = ".", sprite = new { path = "Packages/icon.png" } } })
            Assert.Throws<InvalidOperationException>(() => Execute("PanelTools", "plan",
                new { skin = new { key = "PausePanel", changes = new[] { change } } }));
    }

    [Test]
    public void DefaultScanIncludesOrdinaryAssetsAlongsideResourcesAndScenes()
    {
        // 只解析默认范围，避免加载含失效引用的历史样例场景。
        var resolve = EditorType("ResourceAudit").GetMethod("ResolveRoots", BindingFlags.Static | BindingFlags.NonPublic);
        var roots = (string[])resolve.Invoke(null, new object[] { new JObject() });
        Assert.That(roots, Is.EquivalentTo(new[] { "Assets/Resources", "Assets/Scenes", "Assets/Res" }));
        Assert.That(roots.All(AssetDatabase.IsValidFolder), Is.True);
    }

    [Test]
    public void OrdinaryAssetScanIncludesAudioAndPrefabs()
    {
        var result = Execute("ResourceAudit", "scan", new { roots = new[] { "Assets/Res" } });
        Assert.That(result.Value<int>("errors"), Is.Zero);
        Assert.That(result["byExtension"].Value<int>(".mp3"), Is.Positive);
        Assert.That(result["byExtension"].Value<int>(".prefab"), Is.Positive);
    }

    [Test]
    public void ScanDependentsIncludesFlyingDemonAndKeepsInputCount()
    {
        const string source = "Assets/Scripts/Client/Gameplay/Enemy/FlyingRanged/FlyingRangedEnemy.cs";
        Assert.That(AssetDatabase.LoadAssetAtPath<MonoScript>(source), Is.Not.Null);
        var result = Execute("ResourceAudit", "scan", new { roots = new[] { source }, dependents = true });
        var reverse = result["reverse"];
        Assert.That(result.Value<int>("inputFiles"), Is.EqualTo(1));
        Assert.That(result.Value<int>("files"), Is.EqualTo(1 + reverse.Value<int>("added")));
        Assert.That(reverse["matches"].Any(x => x.Value<string>("path") == "Assets/Res/Prefabs/Enemy/FylingDemonPBRDefault.prefab" &&
            x["sources"].Values<string>().Contains(source)), Is.True);
    }

    [Test]
    public void ScanDeduplicatesPathsAndPreservesOpenScenes()
    {
        const string path = "Assets/Scenes/MainMenuScene.unity";
        var current = SceneManager.GetActiveScene();
        int count = SceneManager.sceneCount;
        var result = Execute("ResourceAudit", "scan", new { roots = new[] { path, path } });
        Assert.That(result.Value<int>("files"), Is.EqualTo(1));
        Assert.That(result.Value<long>("bytes"), Is.GreaterThan(0));
        Assert.That(result["issues"].Any(i => i.Value<string>("code") == "scan-failed"), Is.False);
        Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(current));
        Assert.That(SceneManager.sceneCount, Is.EqualTo(count));
    }

    [Test]
    public void ScanClassifiesHierarchyIssuesAndSummarizesEachMissingField()
    {
        var panel = Execute("PanelTools", "inspect", new { key = "PlayerPanel" })["panels"][0];
        var report = Execute("ResourceAudit", "scan", new { roots = new[] { panel.Value<string>("path") } });
        var byCode = (JObject)report["byCode"];
        var byField = (JObject)report["byField"];
        Assert.That(byCode["hierarchy"], Is.Null);
        Assert.That(byCode["scan-failed"], Is.Null);
        Assert.That(byCode.Properties().Sum(p => p.Value.Value<int>()),
            Is.EqualTo(report.Value<int>("errors") + report.Value<int>("warnings")));
        Assert.That(byField.Properties().Sum(p => p.Value.Value<int>()), Is.EqualTo(byCode.Value<int>("missing-reference")));
        var bindings = panel["issues"].Count(i => i.ToString().EndsWith(" Image.m_Sprite missing reference"));
        Assert.That(byField.Value<int>("Image.m_Sprite"), Is.EqualTo(bindings));
    }

    [TestCase("Assets/../ProjectSettings")]
    [TestCase("Assets/Scenes/MainMenuScene.unity.meta")]
    [TestCase("Packages")]
    [TestCase("Assets/Invalid_No_Such_Asset")]
    public void ScanRejectsInvalidScopes(string path)
    {
        Assert.Throws<InvalidOperationException>(() =>
            Execute("ResourceAudit", "scan", new { roots = new[] { path } }));
    }
}
