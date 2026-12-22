using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ContentTools;

[McpForUnityTool("gogoghost_resources")]
public static class ResourceAudit
{
    private const int FileLimit = 3000;
    private const int DetailLimit = 250;

    public static object HandleCommand(JObject request) => Run(request, Execute);

    private static string[] ResolveRoots(JObject payload)
    {
        return payload["roots"] == null
            ? new[] { "Assets/Resources", "Assets/Scenes", "Assets/Res" }
            : List(payload, "roots", 256).Select(token =>
            {
                Require(token.Type == JTokenType.String, "Expected asset path");
                return token.Value<string>();
            }).ToArray();
    }

    private static object Execute(string action, JObject payload, string digest)
    {
        Require(action == "scan", "Expected scan");
        Fields(payload, "roots", "dependents");
        Require(payload["dependents"] == null || payload["dependents"].Type == JTokenType.Boolean,
            "Expected a boolean dependents flag");
        var roots = ResolveRoots(payload);
        var paths = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string path in roots)
        {
            CheckRoot(path);
            if (AssetDatabase.IsValidFolder(path))
            {
                foreach (string guid in AssetDatabase.FindAssets("", new[] { path }))
                {
                    string asset = AssetDatabase.GUIDToAssetPath(guid);
                    if (!AssetDatabase.IsValidFolder(asset)) paths.Add(asset);
                }
            }
            else paths.Add(path);
        }
        Require(paths.Count > 0 && paths.Count <= FileLimit, "Empty scope or more than 3000 assets. Narrow the roots");
        int inputFiles = paths.Count;
        var reverse = payload.Value<bool>("dependents") ? IncludeDependents(paths) : null;
        var audit = new Audit();
        foreach (string path in paths)
        {
            try { audit.Check(path); }
            catch (Exception error) { audit.Add(path, "scan-failed", error.Message); }
        }
        audit.CheckDuplicates();
        return new
        {
            roots, inputFiles, reverse, files = paths.Count, audit.bytes, audit.byExtension, audit.errors, audit.warnings,
            audit.byCode, audit.byField, affectedFiles = audit.affected.Count, errorFiles = audit.failed.Count,
            truncated = audit.errors + audit.warnings > DetailLimit,
            issues = audit.errorDetails.Concat(audit.advisories).Take(DetailLimit).ToArray(),
            largest = audit.sizes.OrderByDescending(kv => kv.Value).Take(10)
                .Select(kv => new { path = kv.Key, bytes = kv.Value }).ToArray()
        };
    }

    // 只展开 Assets 下场景与预制体的静态引用链。运行时 Resources.Load 字符串需另作试玩验证。
    internal static object IncludeDependents(SortedSet<string> paths)
    {
        var candidates = AssetDatabase.GetAllAssetPaths().Where(path =>
            path.StartsWith("Assets/", StringComparison.Ordinal) &&
            (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) && !paths.Contains(path))
            .OrderBy(path => path, StringComparer.Ordinal).ToArray();
        Require(candidates.Length <= FileLimit, "Too many scene/prefab candidates for reverse lookup");
        var matches = new List<object>();
        var included = new List<string>();
        foreach (string path in candidates)
        {
            var sources = AssetDatabase.GetDependencies(path, true).Where(paths.Contains)
                .OrderBy(p => p, StringComparer.Ordinal).ToArray();
            if (sources.Length == 0) continue;
            included.Add(path);
            if (matches.Count < DetailLimit)
                matches.Add(new { path, count = sources.Length, sources = sources.Take(16).ToArray() });
        }
        Require(paths.Count + included.Count <= FileLimit, "Expanded scope exceeds 3000 assets");
        paths.UnionWith(included);
        return new { candidates = candidates.Length, added = included.Count,
            truncated = matches.Count < included.Count, matches = matches.ToArray() };
    }

    internal static void CheckRoot(string path)
    {
        Require(!string.IsNullOrEmpty(path) && (path == "Assets" || path.StartsWith("Assets/", StringComparison.Ordinal))
                && !path.Contains('\\') && !path.Contains(':') &&
                !path.Split('/').Any(p => string.IsNullOrWhiteSpace(p) || p == "." || p == "..") &&
                !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase), "Invalid Assets path: " + path);
        Require(AssetDatabase.IsValidFolder(path) || (File.Exists(path) &&
                AssetDatabase.GUIDToAssetPath(AssetDatabase.AssetPathToGUID(path)) == path),
            "Unknown asset or wrong case: " + path);
    }

    private sealed class Audit
    {
        public long bytes;
        public int errors, warnings;
        public readonly HashSet<string> affected = new(), failed = new();
        public readonly Dictionary<string, int> byCode = new(), byField = new();
        public readonly List<object> errorDetails = new(), advisories = new();
        public readonly Dictionary<string, long> sizes = new();
        public readonly Dictionary<string, int> byExtension = new();
        private readonly Dictionary<string, string> resourceKeys = new(StringComparer.OrdinalIgnoreCase);

        public void Add(string path, string code, string detail, bool warning = false, string field = null)
        {
            affected.Add(path);
            byCode[code] = byCode.GetValueOrDefault(code) + 1;
            if (field != null) byField[field] = byField.GetValueOrDefault(field) + 1;
            if (warning) warnings++;
            else
            {
                errors++;
                failed.Add(path);
            }
            var details = warning ? advisories : errorDetails;
            if (details.Count < DetailLimit)
                details.Add(new { path, code, detail, severity = warning ? "warning" : "error" });
        }

        public void Check(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            byExtension[ext] = byExtension.GetValueOrDefault(ext) + 1;
            sizes[path] = new FileInfo(path).Length;
            bytes += sizes[path];
            const string marker = "/Resources/";
            int index = path.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index >= 0 && !path.Contains("/Editor/"))
            {
                string key = path.Substring(index + marker.Length, path.Length - index - marker.Length - ext.Length);
                if (!resourceKeys.TryAdd(key, path))
                    Add(path, "resource-key", key + " also used by " + resourceKeys[key]);
            }

            switch (ext)
            {
                case ".prefab":
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null) Add(path, "prefab", "Cannot load prefab");
                    else CheckRootObject(path, prefab);
                    break;
                case ".unity":
                    var scene = EditorSceneManager.OpenPreviewScene(path);
                    Require(scene.IsValid(), "Cannot open preview scene");
                    try
                    {
                        foreach (var root in scene.GetRootGameObjects()) CheckRootObject(path, root);
                    }
                    finally { EditorSceneManager.ClosePreviewScene(scene); }
                    break;
                case ".mat":
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null || material.shader == null || material.shader.name == "Hidden/InternalErrorShader")
                        Add(path, "shader", "Missing material shader");
                    break;
                case ".asset":
                    var asset = AssetDatabase.LoadMainAssetAtPath(path);
                    if (asset == null) Add(path, "missing-asset", "Cannot load main asset");
                    else if (asset is ScriptableObject data)
                        foreach (string field in BrokenReferences(data))
                            Add(path, "missing-reference", field, field: data.GetType().Name + "." + field);
                    break;
            }
            var importer = AssetImporter.GetAtPath(path);
            if (importer is TextureImporter texture)
            {
                texture.GetSourceTextureWidthAndHeight(out int width, out int height);
                if (width > 2048 || height > 2048)
                    Add(path, "large-texture", $"Source {width}x{height}, default max {texture.maxTextureSize}", true);
                if (texture.isReadable) Add(path, "readable-texture", "CPU copy enabled", true);
                if (texture.textureCompression == TextureImporterCompression.Uncompressed)
                    Add(path, "uncompressed-texture", "Default import is uncompressed", true);
                if (texture.textureType == TextureImporterType.Sprite && texture.mipmapEnabled)
                    Add(path, "sprite-mipmaps", "Confirm mipmaps are needed", true);
            }
            if (importer is ModelImporter model && model.isReadable)
                Add(path, "readable-model", "CPU copy enabled", true);
        }

        private void CheckRootObject(string path, GameObject root)
        {
            foreach (var issue in HierarchyIssues(root)) Add(path, issue.code, issue.detail, field: issue.field);
        }

        public void CheckDuplicates()
        {
            using var sha = SHA256.Create();
            foreach (var group in sizes.Where(kv => kv.Value > 0).GroupBy(kv => kv.Value).Where(g => g.Count() > 1))
            {
                var seen = new Dictionary<string, string>();
                foreach (var pair in group)
                {
                    try
                    {
                        using var stream = File.OpenRead(pair.Key);
                        string hash = Hex(sha.ComputeHash(stream));
                        if (!seen.TryAdd(hash, pair.Key))
                            Add(pair.Key, "identical-source", seen[hash] + " (check import settings before reuse)", true);
                    }
                    catch (IOException error) { Add(pair.Key, "hash-failed", error.Message); }
                }
            }
        }
    }

    internal static IEnumerable<string> PrefabIssues(GameObject root) =>
        HierarchyIssues(root).Select(issue => issue.detail);

    private static IEnumerable<(string code, string detail, string field)> HierarchyIssues(GameObject root)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true))
        {
            string name = root.name + "/" + AnimationUtility.CalculateTransformPath(child, root.transform);
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
            if (count > 0) yield return ("missing-script", $"{name} missing scripts: {count}", null);
            if (PrefabUtility.IsPrefabAssetMissing(child.gameObject))
                yield return ("missing-prefab", name + " missing nested prefab", null);
            foreach (var component in child.GetComponents<Component>())
            {
                if (component == null || component is Transform) continue;
                foreach (string field in BrokenReferences(component))
                {
                    string binding = component.GetType().Name + "." + field;
                    yield return ("missing-reference", $"{name} {binding} missing reference", binding);
                }
            }
        }
    }

    // 空的可选字段没有实例 ID，不应当成丢失资源。
    private static IEnumerable<string> BrokenReferences(UnityEngine.Object target)
    {
        using var obj = new SerializedObject(target);
        var field = obj.GetIterator();
        while (field.NextVisible(true))
            if (field.propertyType == SerializedPropertyType.ObjectReference &&
                field.objectReferenceValue == null && field.objectReferenceEntityIdValue != default)
                yield return field.propertyPath;
    }
}
