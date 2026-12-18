using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using static ContentTools;
using static GameDataTools;
using Object = UnityEngine.Object;

internal static class DataBatch
{
    private const string Weapons = "Assets/Resources/Prefabs/GeneratedWeapons";

    private sealed class Change
    {
        public ScriptableObject source;
        public string id, path, prefab;
        public JObject before, after;
        public bool Clone => id != Id(source);
        public string Database => source is WeaponCard ? CardDb : ItemDb;
    }

    internal static JObject Values(ScriptableObject asset)
    {
        var values = new JObject();
        using var obj = new SerializedObject(asset);
        void Read(params string[] names)
        {
            foreach (string name in names)
            {
                var prop = obj.FindProperty(name);
                values[name] = prop.propertyType switch
                {
                    SerializedPropertyType.Integer => new JValue(prop.intValue),
                    SerializedPropertyType.Float => new JValue(prop.floatValue),
                    SerializedPropertyType.String => new JValue(prop.stringValue),
                    _ => throw new InvalidOperationException("Unexpected field type: " + name)
                };
            }
        }
        if (asset is ItemsBase) Read("itemName", "description", "maxStackSize");
        if (asset is WeaponInfo) Read("damage", "shotsPerSecond", "projectileCount",
            "ammoCapacity", "ammoCost", "cardSlotCount", "knockback", "explosionRadius");
        if (asset is WeaponCard) Read("displayName");
        if (asset is PowerCard) Read("damageBonus");
        if (asset is UrgencyCard) Read("fireRateBonus");
        if (asset is SplitCard) Read("projectileCount", "angleStep");
        if (asset is HealItemEffect) Read("amount");
        return values;
    }

    public static object Process(Catalog catalog, string action, JObject payload, string digest)
    {
        Fields(payload, "changes");
        Require(catalog.errors == 0, "Database errors found. Run data validate before editing");
        var changes = new List<Change>();
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in List(payload, "changes", 32))
        {
            var entry = Fields(value, "type", "id", "set", "cloneFrom");
            string type = Text(entry, "type"), id = Text(entry, "id");
            bool clone = entry["cloneFrom"] != null;
            string sourceId = clone ? Text(entry, "cloneFrom") : id;
            var source = catalog.All.SingleOrDefault(a => a.GetType().Name == type && Id(a) == sourceId);
            Require(source != null, $"Missing {type} {sourceId}");
            Require(source is HealItemEffect || catalog.Registered.Contains(source), "Unregistered source: " + sourceId);
            Require(targets.Add(Group(source) + "/" + id), "Repeated target ID: " + id);
            var change = new Change
            {
                source = source, id = id, path = AssetDatabase.GetAssetPath(source), before = Values(source)
            };
            if (clone)
            {
                Require(source is WeaponInfo or UsableItemInfo or PowerCard or SplitCard or UrgencyCard,
                    "Cloning not supported for " + type);
                Require(Regex.IsMatch(id, @"\A[A-Za-z0-9][A-Za-z0-9_-]{0,47}\z") &&
                        !catalog.All.Any(a => Group(a) == Group(source) &&
                            string.Equals(Id(a), id, StringComparison.OrdinalIgnoreCase)), "Invalid or duplicate ID: " + id);
                string folder = source is WeaponCard ? "WeaponCards" : "Items";
                change.path = $"{Root}/{folder}/Generated/{type}_{id}.asset";
                CheckNewPath(change.path);
                if (source is WeaponInfo weapon)
                {
                    Require(weapon.RuntimePrefab != null &&
                            weapon.RuntimePrefab.GetComponentsInChildren<WeaponBase>(true).Length == 1 &&
                            AssetDatabase.GetAssetPath(weapon.RuntimePrefab).EndsWith(".prefab"),
                        "Weapon clone requires one WeaponBase on a runtime prefab: " + sourceId);
                    change.prefab = $"{Weapons}/Weapon_{id}.prefab";
                    CheckNewPath(change.prefab);
                }
            }
            var patch = Fields(entry["set"], change.before.Properties().Select(p => p.Name).ToArray());
            Require(patch.HasValues, "Empty set for " + id);
            change.after = Merge(source, change.before, patch);
            Require(clone || !JToken.DeepEquals(change.before, change.after), "No effective change: " + id);
            changes.Add(change);
        }

        // 同一批的派生模板必须唯一地指向修改前的版本。
        foreach (var change in changes.Where(c => c.Clone))
            Require(!changes.Any(c => !c.Clone && c.source == change.source),
                "Cannot edit and clone the same source in one batch: " + Id(change.source));

        var plan = changes.Select(c => new
        {
            type = c.source.GetType().Name, c.id, cloneFrom = c.Clone ? Id(c.source) : null,
            c.path, c.prefab, register = c.Clone ? c.Database : null, c.before, c.after
        }).ToArray();
        var assets = catalog.All.Concat(new ScriptableObject[] { catalog.Items, catalog.Cards }).ToArray();
        var baseline = assets.Select(Fingerprint).ToArray();
        string hash = Preview("data", action, digest, payload, plan, baseline);
        if (action == "apply") Apply(changes, catalog);
        return new { plan, digest = hash, applied = action == "apply", catalog.warnings };
    }

    private static object Fingerprint(ScriptableObject asset)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        Require(!EditorUtility.IsDirty(asset), "Unsaved config: " + path);
        using var sha = SHA256.Create();
        using var file = File.OpenRead(path);
        return new { path, sha = Hex(sha.ComputeHash(file)), dependencies = AssetDatabase.GetAssetDependencyHash(path).ToString() };
    }

    private static JObject Merge(ScriptableObject source, JObject before, JObject patch)
    {
        var result = (JObject)before.DeepClone();
        foreach (var field in patch.Properties())
        {
            string name = field.Name;
            var value = field.Value;
            switch (before[name].Type)
            {
                case JTokenType.String:
                    result[name] = Text(patch, name, name == "description" ? 512 : 64);
                    break;
                case JTokenType.Integer:
                    int min = name == "projectileCount" || name == "maxStackSize" ? 1 : 0;
                    int max = name == "projectileCount" || name == "cardSlotCount" ? 128 : 1000000;
                    Require(value.Type == JTokenType.Integer && value.Value<long>() >= min &&
                            value.Value<long>() <= max, $"Expected integer in [{min},{max}]: {name}");
                    result[name] = value.Value<int>();
                    break;
                case JTokenType.Float:
                    Require(value.Type == JTokenType.Integer || value.Type == JTokenType.Float, "Expected number: " + name);
                    double number = value.Value<double>();
                    Require(number >= 0 && number <= 1000000, "Expected number in [0,1000000]: " + name);
                    result[name] = (float)number;
                    break;
            }
        }
        if (source is WeaponInfo w && !w.HasInfiniteAmmo)
            Require(result.Value<int>("ammoCost") <= result.Value<int>("ammoCapacity"), "ammoCost exceeds capacity");
        return result;
    }

    private static void Apply(List<Change> changes, Catalog catalog)
    {
        var originals = new Dictionary<ScriptableObject, string>();
        var created = new List<string>();
        var folders = new HashSet<string>();
        void Backup(ScriptableObject asset)
        {
            if (originals.ContainsKey(asset)) return;
            string path = AssetDatabase.GetAssetPath(asset);
            Require(AssetDatabase.IsOpenForEdit(asset) && !new FileInfo(path).IsReadOnly, "Not editable: " + path);
            originals.Add(asset, EditorJsonUtility.ToJson(asset));
        }

        void Prepare(string path)
        {
            string folder = path[..path.LastIndexOf('/')];
            if (!AssetDatabase.IsValidFolder(folder)) folders.Add(folder);
            EnsureFolder(folder);
            CheckNewPath(path);
            created.Add(path);
        }

        foreach (var c in changes)
        {
            if (!c.Clone) Backup(c.source);
            else if (c.source is WeaponCard) Backup(catalog.Cards);
            else Backup(catalog.Items);
        }

        try
        {
            foreach (var c in changes)
            {
                var target = c.source;
                if (c.Clone)
                {
                    Prepare(c.path);
                    target = Object.Instantiate(c.source);
                    try
                    {
                        target.name = Path.GetFileNameWithoutExtension(c.path);
                        using var props = new SerializedObject(target);
                        props.FindProperty(target is WeaponCard ? "id" : "itemID").stringValue = c.id;
                        props.ApplyModifiedPropertiesWithoutUndo();
                        AssetDatabase.CreateAsset(target, c.path);
                        Require(AssetDatabase.GetAssetPath(target) == c.path, "Create failed: " + c.path);
                    }
                    finally
                    {
                        if (target != null && !EditorUtility.IsPersistent(target)) Object.DestroyImmediate(target);
                    }
                }

                using var obj = new SerializedObject(target);
                foreach (var field in c.after.Properties())
                {
                    var prop = obj.FindProperty(field.Name);
                    switch (prop.propertyType)
                    {
                        case SerializedPropertyType.String: prop.stringValue = field.Value.Value<string>(); break;
                        case SerializedPropertyType.Float: prop.floatValue = field.Value.Value<float>(); break;
                        case SerializedPropertyType.Integer: prop.intValue = field.Value.Value<int>(); break;
                    }
                }
                if (c.prefab != null)
                {
                    Prepare(c.prefab);
                    obj.FindProperty("runtimePrefab").objectReferenceValue = CopyWeapon((WeaponInfo)target, c.prefab);
                }
                obj.ApplyModifiedPropertiesWithoutUndo();
                Save(target);
                if (!c.Clone) continue;
                if (target is WeaponCard) Append(catalog.Cards, "allCards", target);
                else Append(catalog.Items, "allItems", target);
            }

            if (originals.ContainsKey(catalog.Items)) Save(catalog.Items);
            if (originals.ContainsKey(catalog.Cards)) Save(catalog.Cards);
            catalog.Items.Init();
            catalog.Cards.Init();
            foreach (var c in changes)
            {
                var saved = AssetDatabase.LoadAssetAtPath<ScriptableObject>(c.path);
                Require(saved != null && Id(saved) == c.id && JToken.DeepEquals(Values(saved), c.after),
                    "Config verification failed: " + c.path);
                if (saved is ItemsBase item)
                    Require(catalog.Items.GetItemOrDefault(c.id) == item, "Item registration failed: " + c.id);
                if (saved is WeaponCard card)
                    Require(catalog.Cards.GetCardOrDefault(c.id) == card, "Card registration failed: " + c.id);
                if (c.prefab != null)
                {
                    var weapon = (WeaponInfo)saved;
                    Require(AssetDatabase.GetAssetPath(weapon.RuntimePrefab) == c.prefab &&
                            weapon.RuntimePrefab.GetComponentInChildren<WeaponBase>(true).WeaponInfo == weapon,
                        "Weapon reference verification failed: " + c.id);
                }
            }
            Require(new Catalog().errors == 0, "Post-write catalog validation failed");
        }
        catch (Exception failure)
        {
            var pending = new List<string>();
            foreach (var pair in originals)
            {
                try
                {
                    EditorJsonUtility.FromJsonOverwrite(pair.Value, pair.Key);
                    Save(pair.Key);
                }
                catch { pending.Add(AssetDatabase.GetAssetPath(pair.Key)); }
            }
            // 若原数据库无法恢复，保留新资产以免留下悬空引用。
            if (pending.Count == 0)
            {
                created.Reverse();
                foreach (string path in created)
                    if (File.Exists(path) && !AssetDatabase.DeleteAsset(path)) pending.Add(path);
                foreach (string folder in folders)
                    if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
                        AssetDatabase.DeleteAsset(folder);
            }
            catalog.Items.Init();
            catalog.Cards.Init();
            string detail = pending.Count == 0 ? "Changes reverted" : "Review rollback: " + string.Join(", ", pending);
            throw new InvalidOperationException(failure.Message + ". " + detail, failure);
        }
    }

    private static void Save(ScriptableObject target)
    {
        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssetIfDirty(target);
        Require(!EditorUtility.IsDirty(target), "Save failed: " + AssetDatabase.GetAssetPath(target));
    }

    private static void Append(ScriptableObject db, string field, ScriptableObject target)
    {
        using var props = new SerializedObject(db);
        var list = props.FindProperty(field);
        int index = list.arraySize++;
        list.GetArrayElementAtIndex(index).objectReferenceValue = target;
        props.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CopyWeapon(WeaponInfo target, string path)
    {
        var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(target.RuntimePrefab));
        try
        {
            var weapon = root.GetComponentInChildren<WeaponBase>(true);
            using var props = new SerializedObject(weapon);
            props.FindProperty("weaponInfo").objectReferenceValue = target;
            props.ApplyModifiedPropertiesWithoutUndo();
            var copy = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
            Require(ok && copy != null, "Failed to save weapon prefab: " + path);
            return copy;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
