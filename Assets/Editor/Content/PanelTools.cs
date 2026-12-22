using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ContentTools;

[McpForUnityTool("gogoghost_ui")]
public static class PanelTools
{
    private const string Root = "Assets/Resources/Prefabs/Panel/";
    private const string Folder = Root + "Generated";
    private const string Registry = "Assets/Scripts/Client/UI/Registry/GeneratedPanelRegistry.cs";
    private const string GlyphFolder = "Assets/Fonts/DialogGlyphs";
    private const string SourceFont = "Assets/Fonts/AlibabaPuHuiTi-3-55-Regular/AlibabaPuHuiTi-3-55-Regular.ttf";
    private const string Font = "Assets/Fonts/AlibabaPuHuiTi-3-55-Regular/my_AlibabaPuHuiTi-3-55-Regular.asset";

    public static object HandleCommand(JObject request) => Run(request, Execute);

    private static object Execute(string action, JObject payload, string digest)
    {
        var paths = PanelRegistry.CreatePanelPaths();
        if (action == "inspect")
        {
            Fields(payload, "key");
            string key = payload["key"] == null ? null : Text(payload, "key");
            Require(key == null || paths.ContainsKey(key), "Unknown UIConst key: " + key);
            var panels = paths.Where(p => key == null || p.Key == key).OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => Inspect(p.Key, Root + p.Value + ".prefab", key != null)).ToArray();
            return new { panels, errors = panels.Sum(p => p.issues.Count) };
        }

        if (payload["skin"] != null)
        {
            var skin = Fields(payload["skin"], "key", "changes");
            string key = Text(skin, "key");
            Require(paths.TryGetValue(key, out string relative), "Unknown UIConst key: " + key);
            return PanelSkin.Process(action, payload, digest, Root + relative + ".prefab");
        }
        Fields(payload, "panels");
        var panelsToBuild = List(payload, "panels", 10);
        var keys = new HashSet<string>(paths.Keys, StringComparer.OrdinalIgnoreCase);
        var previous = paths.Where(p => p.Value == "Generated/" + p.Key).Select(p => p.Key).ToArray();
        string oldCode = File.Exists(Registry) ? File.ReadAllText(Registry) : null;
        if (oldCode == null)
        {
            Require(previous.Length == 0, "Generated panel registry missing");
            CheckNewPath(Registry);
        }
        else Require(oldCode.Replace("\r\n", "\n") == RegistryCode(previous),
            "Registry modified or compilation pending. Review GeneratedPanelRegistry.cs");
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Font);
        Require(font != null, "Missing TMP font: " + Font);

        var text = new List<string>();
        var additions = new List<string>();
        foreach (var entry in panelsToBuild)
        {
            var panel = Fields(entry, "key", "title", "body", "buttons", "columns");
            string key = Text(panel, "key", 48);
            Require(Regex.IsMatch(key, @"\A[A-Z][A-Za-z0-9]+Panel\z") && keys.Add(key) &&
                    key != nameof(GeneratedDialogPanel) && typeof(UIConst).GetMember(key).Length == 0,
                "Invalid or duplicate panel key: " + key);
            CheckNewPath(PrefabPath(key));
            string title = Text(panel, "title", 24);
            string body = Text(panel, "body", 156);
            Require(!title.Contains('\n') && body.Count(c => c == '\n') < 5, "Too many lines in " + key);
            text.Add(title);
            text.Add(body);
            if (panel["columns"] != null)
            {
                var columns = List(panel, "columns", 2);
                Require(columns.Count == 2 && body.Length <= 40 && !body.Contains('\n'),
                    "Expected two columns and a short single-line subtitle");
                foreach (var token in columns)
                {
                    var column = Fields(token, "heading", "body");
                    string heading = Text(column, "heading", 20);
                    string lines = Text(column, "body", 96);
                    Require(!heading.Contains('\n') && lines.Split('\n').Length <= 4 &&
                            lines.Split('\n').All(line => line.Length <= 24), "Invalid column text");
                    text.Add(heading);
                    text.Add(lines);
                }
            }
            var buttonKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Title", "Body", "Accent", "Left", "Right" };
            bool canClose = false;
            foreach (var token in List(panel, "buttons", 3))
            {
                var button = Fields(token, "key", "label", "close");
                string buttonKey = Text(button, "key", 32);
                Require(Regex.IsMatch(buttonKey, @"\A[A-Za-z][A-Za-z0-9]*\z") && buttonKeys.Add(buttonKey),
                    "Invalid or duplicate button key: " + buttonKey);
                string label = Text(button, "label", 10);
                Require(!label.Contains('\n'), "Expected single-line button");
                text.Add(label);
                Require(button["close"]?.Type == JTokenType.Boolean, "Each button needs a boolean close");
                canClose |= button.Value<bool>("close");
            }
            Require(canClose, "At least one button must close " + key);
            additions.Add(key);
        }

        string characters = new string(text.SelectMany(value => value)
            .Where(c => c != '\n').Distinct().OrderBy(c => c).ToArray());
        string missing = Missing(font, characters);
        string fontPath = Font;
        string fontBaseline = AssetDatabase.GetAssetDependencyHash(Font).ToString();
        bool createFont = false;
        if (missing.Length > 0)
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(SourceFont);
            Require(ttf != null, "Missing source font: " + SourceFont);
            string unsupported = new string(missing.Where(c => char.IsSurrogate(c) || !ttf.HasCharacter(c)).ToArray());
            Require(unsupported.Length == 0, "Unsupported glyphs: " + unsupported);
            fontBaseline += AssetDatabase.GetAssetDependencyHash(SourceFont).ToString();
            using var sha = System.Security.Cryptography.SHA256.Create();
            string signature = Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(fontBaseline + missing)))[..16];
            fontPath = GlyphFolder + "/Dialog_" + signature + ".asset";
            createFont = !File.Exists(fontPath);
            if (createFont) CheckNewPath(fontPath);
            else
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
                Require(font != null && Missing(font, characters).Length == 0, "Invalid dialog font: " + fontPath);
                fontBaseline += AssetDatabase.GetAssetDependencyHash(fontPath).ToString();
            }
        }
        string source = RegistryCode(previous.Concat(additions));
        var plan = new
        {
            registry = Registry, prefabs = additions.Select(PrefabPath).ToArray(), panels = panelsToBuild,
            extraGlyphs = missing, fontPath, createFont
        };
        string hash = Preview("ui", action, digest, payload, plan, new { oldCode, source, fontBaseline });
        if (action == "apply") Create(panelsToBuild, font, source, oldCode, createFont ? fontPath : null, missing);
        return new { plan, digest = hash, applied = action == "apply", recompile = action == "apply" };
    }

    private static string Missing(TMP_FontAsset font, string value) => new string((value ?? "")
        .Where(c => c != '\n' && c != '\r' && c != '\t' && (font == null || !font.HasCharacter(c, true, false)))
        .Distinct().ToArray());

    // 字库只烘焙缺字，原静态字库作为回退。相同缺字集合复用同一个小图集。
    private static TMP_FontAsset Supplement(TMP_FontAsset original, string path, string missing)
    {
        var ttf = AssetDatabase.LoadAssetAtPath<Font>(SourceFont);
        int size = missing.Length < 8 ? 256 : 512;
        var font = TMP_FontAsset.CreateFontAsset(ttf, 56, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
            size, size, AtlasPopulationMode.Dynamic, true);
        Require(font != null, "Cannot create supplemental font");
        font.name = Path.GetFileNameWithoutExtension(path);
        font.material.name = font.name + " Material";
        AssetDatabase.CreateAsset(font, path);
        Require(AssetDatabase.GetAssetPath(font) == path, "Cannot save " + path);
        AssetDatabase.AddObjectToAsset(font.material, font);
        bool added = font.TryAddCharacters(missing, out string unavailable);
        for (int i = 0; i < font.atlasTextureCount; i++)
        {
            var atlas = font.atlasTextures[i];
            atlas.name = font.name + " Atlas " + i;
            if (!EditorUtility.IsPersistent(atlas)) AssetDatabase.AddObjectToAsset(atlas, font);
            EditorUtility.SetDirty(atlas);
        }
        Require(added, "Cannot bake characters: " + unavailable);
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        font.fallbackFontAssetTable = new List<TMP_FontAsset> { original };
        EditorUtility.SetDirty(font.material);
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssetIfDirty(font);
        Require(Missing(font, missing).Length == 0, "Glyph verification failed");
        return font;
    }

    private static string PrefabPath(string key) => Folder + "/" + key + ".prefab";

    // 注册表只写入经过白名单验证的标识符。文案留在预制体里。
    private static string RegistryCode(IEnumerable<string> names)
    {
        var keys = names.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        var code = new StringBuilder("// Generated by GoGoGhost PanelTools\nusing System.Collections.Generic;\n\n");
        code.Append("public static partial class UIConst\n{\n");
        foreach (string key in keys) code.Append($"    public const string {key} = \"{key}\";\n");
        code.Append("}\n\npublic static partial class PanelRegistry\n{\n");
        code.Append("    static partial void RegisterGeneratedPanels(Dictionary<string, string> paths)\n    {\n");
        foreach (string key in keys) code.Append($"        paths.Add(UIConst.{key}, \"Generated/{key}\");\n");
        return code.Append("    }\n}\n").ToString();
    }

    private static void Create(JArray entries, TMP_FontAsset font, string source, string oldCode,
        string createFontPath, string missing)
    {
        bool createdFolder = !AssetDatabase.IsValidFolder(Folder);
        bool newGlyphFolder = !AssetDatabase.IsValidFolder(GlyphFolder);
        var created = new List<string>();
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            EnsureFolder(Folder);
            if (createFontPath != null)
            {
                EnsureFolder(GlyphFolder);
                CheckNewPath(createFontPath);
                created.Add(createFontPath);
                font = Supplement(font, createFontPath, missing);
            }
            foreach (JObject entry in entries)
            {
                string key = entry.Value<string>("key");
                string path = PrefabPath(key);
                var root = Build(preview, font, entry);
                CheckNewPath(path);
                created.Add(path);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                Require(ok, "Cannot save " + path);
                var report = Inspect(key, path, true);
                Require(report.issues.Count == 0, "Invalid panel: " + string.Join(", ", report.issues));
            }
        }
        catch
        {
            Rollback();
            throw;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }

        // 最后才触发 C# 导入，避免在写入预制体途中重载。
        try
        {
            File.WriteAllText(Registry, source, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(Registry);
        }
        catch
        {
            Rollback();
            if (oldCode != null) File.WriteAllText(Registry, oldCode, new UTF8Encoding(false));
            else if (File.Exists(Registry)) AssetDatabase.DeleteAsset(Registry);
            throw;
        }

        void Rollback()
        {
            created.Reverse();
            foreach (string path in created)
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            if (createdFolder && Directory.Exists(Folder) && !Directory.EnumerateFileSystemEntries(Folder).Any())
                AssetDatabase.DeleteAsset(Folder);
            if (newGlyphFolder && Directory.Exists(GlyphFolder) && !Directory.EnumerateFileSystemEntries(GlyphFolder).Any())
                AssetDatabase.DeleteAsset(GlyphFolder);
        }
    }

    private static GameObject Build(Scene scene, TMP_FontAsset font, JObject entry)
    {
        RectTransform Node(string name, Transform parent, float width, float height, float y = 0, float x = 0)
        {
            var node = new GameObject(name, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(node, scene);
            var rect = (RectTransform)node.transform;
            if (parent != null) rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        Image Fill(RectTransform rect, Color32 color, bool hit = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = hit;
            return image;
        }

        TMP_Text Label(string name, RectTransform parent, string value, int size, int width, int height,
            float y, Color32 color)
        {
            var label = Node(name, parent, width, height, y).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.richText = false;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = size;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        var ink = new Color32(16, 24, 36, 255);
        var accent = new Color32(113, 239, 205, 255);
        var root = Node(entry.Value<string>("key"), null, 0, 0);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        Fill(root, new Color32(4, 9, 16, 175), true);
        var columns = entry["columns"] as JArray;
        bool compare = columns != null;
        int width = compare ? 1116 : 840;
        int height = compare ? 652 : 468;
        Fill(Node("Shadow", root, width + 4, height + 4, -10), new Color32(0, 0, 0, 90));
        var dialog = Node("Dialog", root, width, height);
        Fill(dialog, ink);
        Fill(Node("Accent", dialog, 92, 6, height / 2 - 34), accent);
        var title = Label("Title", dialog, entry.Value<string>("title"), 48, width - 96, 80,
            compare ? 231 : 132, Color.white);
        title.fontStyle = FontStyles.Bold;
        var muted = new Color32(202, 214, 232, 255);
        var body = Label("Body", dialog, entry.Value<string>("body"), compare ? 26 : 30, width - 124,
            compare ? 48 : 164, compare ? 172 : 0, muted);

        var panel = root.gameObject.AddComponent<GeneratedDialogPanel>();
        using var bindings = new SerializedObject(panel);
        bindings.FindProperty("titleText").objectReferenceValue = title;
        bindings.FindProperty("bodyText").objectReferenceValue = body;
        if (compare)
        {
            var fields = bindings.FindProperty("columns");
            fields.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var card = Node(i == 0 ? "Left" : "Right", dialog, 492, 270, -12, i == 0 ? -258 : 258);
                Fill(card, i == 0 ? new Color32(32, 47, 66, 255) : new Color32(22, 63, 66, 255));
                var heading = Label("Heading", card, columns[i].Value<string>("heading"), 34, 444, 58, 84,
                    i == 0 ? Color.white : accent);
                heading.fontStyle = FontStyles.Bold;
                var lines = Label("Values", card, columns[i].Value<string>("body"), 28, 444, 166, -36, muted);
                var slot = fields.GetArrayElementAtIndex(i);
                slot.FindPropertyRelative("heading").objectReferenceValue = heading;
                slot.FindPropertyRelative("body").objectReferenceValue = lines;
            }
        }
        var choices = bindings.FindProperty("choices");
        var buttons = (JArray)entry["buttons"];
        choices.arraySize = buttons.Count;
        int stride = Math.Min(314, 756 / buttons.Count);
        for (int i = 0; i < buttons.Count; i++)
        {
            var spec = (JObject)buttons[i];
            string key = spec.Value<string>("key");
            var rect = Node(key, dialog, stride - 18, 82, compare ? -232 : -148, (i - (buttons.Count - 1) * .5f) * stride);
            var image = Fill(rect, i == 0 ? accent : new Color32(49, 68, 91, 255), true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = Label("Label", rect, spec.Value<string>("label"), 30, stride - 38, 64, 0,
                i == 0 ? ink : Color.white);
            label.fontStyle = FontStyles.Bold;
            var slot = choices.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("button").objectReferenceValue = button;
            slot.FindPropertyRelative("key").stringValue = key;
            slot.FindPropertyRelative("close").boolValue = spec.Value<bool>("close");
        }
        bindings.ApplyModifiedPropertiesWithoutUndo();
        return root.gameObject;
    }

    private sealed class PanelReport
    {
        public string key, path, component;
        public int buttonCount, textCount;
        public List<string> issues = new();
        public object details;
    }

    private static object Layout(Transform node)
    {
        if (!(node is RectTransform rect)) return null;
        float[] Pair(Vector2 v) => new[] { v.x, v.y };
        return new
        {
            sibling = rect.GetSiblingIndex(), active = node.gameObject.activeSelf,
            anchorMin = Pair(rect.anchorMin), anchorMax = Pair(rect.anchorMax),
            pivot = Pair(rect.pivot), position = Pair(rect.anchoredPosition), size = Pair(rect.sizeDelta)
        };
    }

    private static PanelReport Inspect(string key, string path, bool detailed)
    {
        var report = new PanelReport { key = key, path = path };
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (root == null)
        {
            report.issues.Add("Missing prefab");
            return report;
        }
        var panel = root.GetComponent<BasePanel>();
        if (panel == null) report.issues.Add("Missing BasePanel on root");
        else report.component = panel.GetType().Name;
        if (!(root.transform is RectTransform)) report.issues.Add("Missing RectTransform on root");
        report.issues.AddRange(ResourceAudit.PrefabIssues(root));
        var buttons = root.GetComponentsInChildren<Button>(true);
        var labels = root.GetComponentsInChildren<TMP_Text>(true);
        report.buttonCount = buttons.Length;
        report.textCount = labels.Length;
        if (panel is GeneratedDialogPanel)
        {
            foreach (var label in labels)
            {
                string absent = Missing(label.font, label.text);
                if (absent.Length > 0) report.issues.Add(label.name + " missing glyphs: " + absent);
            }
        }
        var choices = new List<object>();
        var refs = new List<object>();
        if (panel != null)
        {
            using var obj = new SerializedObject(panel);
            var field = obj.GetIterator();
            while (field.NextVisible(true))
            {
                if (field.propertyType != SerializedPropertyType.ObjectReference || field.propertyPath == "m_Script")
                    continue;
                var target = field.objectReferenceValue;
                refs.Add(new { field = field.propertyPath, target = target == null ? null : target.name });
                if (target == null && panel is GeneratedDialogPanel)
                    report.issues.Add("Unbound generated field: " + field.propertyPath);
            }
            if (panel is GeneratedDialogPanel)
            {
                var slots = obj.FindProperty("choices");
                if (buttons.Length == 0 || slots.arraySize != buttons.Length)
                    report.issues.Add("Button binding count mismatch");
                var assigned = new HashSet<Button>();
                bool canClose = false;
                for (int i = 0; i < slots.arraySize; i++)
                {
                    var slot = slots.GetArrayElementAtIndex(i);
                    var button = slot.FindPropertyRelative("button").objectReferenceValue as Button;
                    string id = slot.FindPropertyRelative("key").stringValue;
                    bool close = slot.FindPropertyRelative("close").boolValue;
                    if (button == null || button.name != id || !buttons.Contains(button) || !assigned.Add(button))
                        report.issues.Add("Invalid choice binding: " + id);
                    canClose |= close;
                    choices.Add(new { key = id, close });
                }
                if (!canClose) report.issues.Add("No close button");
            }
        }
        if (detailed)
        {
            string PathOf(Component c) => c.transform == root.transform ? "." :
                AnimationUtility.CalculateTransformPath(c.transform, root.transform);
            report.details = new
            {
                bindings = refs, choices, layout = Layout(root.transform),
                images = root.GetComponentsInChildren<Image>(true).Select(i => new
                {
                    path = PathOf(i), layout = Layout(i.transform), i.raycastTarget,
                    color = PanelSkin.ColorHex(i.color), sprite = PanelSkin.SpriteInfo(i.sprite), type = i.type.ToString()
                }).ToArray(),
                buttons = buttons.Select(b => new
                {
                    path = PathOf(b), layout = Layout(b.transform), b.interactable, hasGraphic = b.targetGraphic != null,
                    persistentListeners = b.onClick.GetPersistentEventCount()
                }).ToArray(),
                texts = labels.Select(t => new
                {
                    path = PathOf(t), layout = Layout(t.transform), t.raycastTarget, t.text, font = t.font == null ? null : t.font.name,
                    color = PanelSkin.ColorHex(t.color), t.fontSize, t.enableAutoSizing, missingGlyphs = Missing(t.font, t.text)
                }).ToArray()
            };
        }
        return report;
    }
}
