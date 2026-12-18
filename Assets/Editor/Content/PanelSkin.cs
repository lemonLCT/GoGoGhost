using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static ContentTools;

internal static class PanelSkin
{
    internal static string ColorHex(Color value) => "#" + ColorUtility.ToHtmlStringRGBA(value);

    internal static object SpriteInfo(Sprite sprite) => sprite == null ? null : new
    {
        path = AssetDatabase.GetAssetPath(sprite), sprite.name,
        width = sprite.rect.width, height = sprite.rect.height,
        border = new[] { sprite.border.x, sprite.border.y, sprite.border.z, sprite.border.w }
    };

    private static Sprite ResolveSprite(JObject request)
    {
        string path = Text(request, "path", 256);
        ResourceAudit.CheckRoot(path);
        Require(!AssetDatabase.IsValidFolder(path), "Expected a sprite file");
        string name = request["name"] == null ? null : Text(request, "name", 128);
        var matches = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .Where(s => name == null || s.name == name).ToArray();
        Require(matches.Length == 1, "No unique sprite. Specify the exact imported sprite name for " + path);
        return matches[0];
    }

    private sealed class Change
    {
        public string path;
        public Graphic target;
        public Color before, after;
        public Sprite original, replacement;

        public void Set(bool restore)
        {
            if (before != after) target.color = restore ? before : after;
            if (original != replacement) ((Image)target).sprite = restore ? original : replacement;
            EditorUtility.SetDirty(target);
        }
    }

    public static object Process(string action, JObject payload, string digest, string path)
    {
        Fields(payload, "skin");
        var request = Fields(payload["skin"], "key", "changes");
        GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Require(root && root.GetComponent<BasePanel>() &&
                PrefabUtility.GetPrefabAssetType(root) == PrefabAssetType.Regular, "Expected a regular panel prefab");
        Require(!ResourceAudit.PrefabIssues(root).Any(), "Resolve missing panel references before reskinning");
        Require(!root.GetComponentsInChildren<Component>(true).Any(c =>
            EditorUtility.IsDirty(c) || EditorUtility.IsDirty(c.gameObject)), "Panel has unsaved changes");
        var targets = root.GetComponentsInChildren<Graphic>(true).Where(c => c is Image or TMP_Text)
            .ToLookup(c => c.transform == root.transform ? "." :
                AnimationUtility.CalculateTransformPath(c.transform, root.transform), StringComparer.Ordinal);
        var paths = new HashSet<string>();
        var edits = new List<Change>();
        var dependencies = new SortedSet<string>(StringComparer.Ordinal) { path };
        foreach (var item in List(request, "changes", 64))
        {
            var change = Fields(item, "path", "color", "sprite");
            string node = Text(change, "path", 512);
            Require(paths.Add(node) && targets[node].Count() == 1, "Missing, ambiguous or repeated graphic: " + node);
            Graphic target = targets[node].Single();
            Require(!PrefabUtility.IsPartOfPrefabInstance(target.gameObject), "Nested prefab: " + node);
            var edit = new Change { path = node, target = target, before = target.color, after = target.color,
                original = (target as Image)?.sprite, replacement = (target as Image)?.sprite };
            if (change["color"] != null)
            {
                string hex = Text(change, "color", 9);
                Require(Regex.IsMatch(hex, @"\A#[a-fA-F0-9]{6}([a-fA-F0-9]{2})?\z") &&
                        ColorUtility.TryParseHtmlString(hex, out edit.after), "Expected #RRGGBB or #RRGGBBAA");
                if (hex.Length == 7) edit.after.a = edit.before.a;
            }
            if (change["sprite"] != null)
            {
                Require(target is Image, "A sprite requires an Image");
                edit.replacement = ResolveSprite(Fields(change["sprite"], "path", "name"));
                dependencies.Add(AssetDatabase.GetAssetPath(edit.replacement));
                if (((Image)target).type == Image.Type.Sliced)
                    Require(edit.replacement.border != Vector4.zero, "Sliced image requires sprite borders: " + node);
            }
            Require(edit.original != edit.replacement || edit.before != edit.after, "No effective change: " + node);
            edits.Add(edit);
        }

        var plan = new
        {
            path, changes = edits.Select(e => new
            {
                e.path, type = e.target.GetType().Name,
                before = new { color = ColorHex(e.before), sprite = SpriteInfo(e.original) },
                after = new { color = ColorHex(e.after), sprite = SpriteInfo(e.replacement) }
            }).ToArray()
        };
        using var sha = SHA256.Create();
        var baseline = dependencies.Select(p =>
        {
            using var file = File.OpenRead(p);
            return new { path = p, dependency = AssetDatabase.GetAssetDependencyHash(p).ToString(),
                hash = Hex(sha.ComputeHash(file)) };
        }).ToArray();
        string hash = Preview("skin", action, digest, payload, plan, baseline);
        if (action == "apply") Save(root, edits, path);
        return new { plan, digest = hash, applied = action == "apply", recompile = false };
    }

    // 直接保存同一普通预制体的图形属性，保留层级、组件、事件和对象标识。
    private static void Save(GameObject root, List<Change> edits, string path)
    {
        Require(AssetDatabase.IsOpenForEdit(root) && !new FileInfo(path).IsReadOnly, "Not editable: " + path);
        void Write(bool restore)
        {
            foreach (var edit in edits) edit.Set(restore);
            PrefabUtility.SavePrefabAsset(root, out bool saved);
            Require(saved, "Cannot save " + path);
        }

        try
        {
            Write(false);
            Require(edits.All(e => ColorHex(e.target.color) == ColorHex(e.after) &&
                    (e.target as Image)?.sprite == e.replacement), "Visual properties did not persist");
        }
        catch
        {
            Write(true);
            throw;
        }
    }
}
