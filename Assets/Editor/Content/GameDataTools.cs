using System;
using System.Collections.Generic;
using System.Linq;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using static ContentTools;

[McpForUnityTool("gogoghost_data")]
public static class GameDataTools
{
    internal const string Root = "Assets/Resources/GameData";
    internal const string ItemDb = Root + "/Items/ItemDatabase.asset";
    internal const string CardDb = Root + "/WeaponCards/WeaponCardDatabase.asset";

    public static object HandleCommand(JObject request) => Run(request, Execute);

    private static object Execute(string action, JObject payload, string digest)
    {
        var catalog = new Catalog();
        if (action == "validate")
        {
            Fields(payload);
            return new
            {
                assets = catalog.All.Length, items = catalog.Registered.OfType<ItemsBase>().Count(),
                cards = catalog.Registered.OfType<WeaponCard>().Count(),
                catalog.errors, catalog.warnings, catalog.issues
            };
        }
        if (action == "query")
        {
            Fields(payload, "type", "id", "name");
            string Filter(string key) => payload[key] == null ? null : Text(payload, key, 100);
            string type = Filter("type"), id = Filter("id"), name = Filter("name");
            var matches = catalog.All.Where(asset =>
                (type == null || asset.GetType().Name == type) && (id == null || Id(asset) == id) &&
                (name == null || Name(asset).IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 asset.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
            Require(matches.Length > 0, "No matching GoGoGhost config");
            var rows = matches.Select(asset => new
            {
                type = asset.GetType().Name, id = Id(asset), name = Name(asset),
                path = AssetDatabase.GetAssetPath(asset),
                registered = asset is ItemEffect ? (bool?)null : catalog.Registered.Contains(asset),
                values = DataBatch.Values(asset), details = Details(asset),
                dependencies = AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(asset), false)
                    .Where(path => !path.EndsWith(".cs")).OrderBy(path => path, StringComparer.Ordinal).ToArray()
            }).ToArray();
            return new { count = rows.Length, rows };
        }
        return DataBatch.Process(catalog, action, payload, digest);
    }

    internal static string Id(ScriptableObject asset) => asset switch
    {
        ItemsBase item => item.ItemID,
        WeaponCard card => card.Id,
        _ => asset.name
    };

    private static string Name(ScriptableObject asset) => asset switch
    {
        ItemsBase item => item.ItemName ?? "",
        WeaponCard card => card.DisplayName,
        _ => asset.name
    };

    private static object Details(ScriptableObject asset)
    {
        if (asset is WeaponInfo w)
            return new
            {
                itemType = w.ItemType.ToString(), weaponKind = w.WeaponKind.ToString(), w.HasInfiniteAmmo,
                runtimePrefab = AssetDatabase.GetAssetPath(w.RuntimePrefab),
                hudPrefab = AssetDatabase.GetAssetPath(w.HudPrefab),
                nominalDps = w.Damage > 0 && w.ShotsPerSecond > 0 && w.ProjectileCount > 0
                    ? (double?)w.Damage * w.ShotsPerSecond * w.ProjectileCount : null
            };
        if (asset is UsableItemInfo usable)
            return new
            {
                usable.CanUse, usable.ConsumeOnUse, itemType = usable.ItemType.ToString(),
                effects = usable.Effects?.Select(effect => effect == null ? null : AssetDatabase.GetAssetPath(effect)).ToArray()
            };
        if (asset is WeaponCard card) return new { cardType = card.CardType.ToString() };
        return null;
    }

    internal static string Group(ScriptableObject asset) =>
        asset is WeaponCard ? "card" : asset is ItemsBase ? "item" : "effect";

    internal sealed class Catalog
    {
        public readonly ItemDatabase Items = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDb);
        public readonly WeaponCardDatabase Cards = AssetDatabase.LoadAssetAtPath<WeaponCardDatabase>(CardDb);
        public readonly ScriptableObject[] All;
        public readonly HashSet<ScriptableObject> Registered = new();
        public readonly List<object> issues = new();
        public int errors, warnings;

        public Catalog()
        {
            All = AssetDatabase.FindAssets("t:ScriptableObject", new[] { Root })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<ScriptableObject>)
                .Where(asset => asset is ItemsBase or WeaponCard or HealItemEffect).ToArray();
            ReadDatabase(Items, ItemDb, "allItems");
            ReadDatabase(Cards, CardDb, "allCards");
            var keys = new Dictionary<string, string>();
            foreach (var asset in All)
            {
                string path = AssetDatabase.GetAssetPath(asset);
                string id = Id(asset);
                string key = Group(asset) + "/" + id;
                if (string.IsNullOrWhiteSpace(id) || id != id.Trim()) Add(path, "invalid-id");
                else if (!keys.TryAdd(key, path)) Add(path, "duplicate-id", id + " also used by " + keys[key]);
                if (asset is not ItemEffect && !Registered.Contains(asset)) Add(path, "unregistered", id, true);
                if (string.IsNullOrWhiteSpace(Name(asset))) Add(path, "missing-name", id, true);
                if (asset is ItemsBase item)
                {
                    if (item.ItemType == ItemType.None) Add(path, "item-type-none", id, true);
                    if (item.MaxStackSize < 1) Add(path, "invalid-stack", id);
                }
                if (asset is WeaponInfo w)
                {
                    if (w.RuntimePrefab == null) Add(path, "restore-prefab-missing", id, true);
                    else
                    {
                        var component = w.RuntimePrefab.GetComponentInChildren<WeaponBase>(true);
                        if (component == null || (component.WeaponInfo != null && component.WeaponInfo != w))
                            Add(path, "weapon-binding", AssetDatabase.GetAssetPath(w.RuntimePrefab));
                        else if (component.WeaponInfo == null)
                            Add(path, "check-runtime-fallback", AssetDatabase.GetAssetPath(w.RuntimePrefab), true);
                    }
                    if (w.ShotsPerSecond <= 0 || w.ProjectileCount <= 0 || w.Damage <= 0)
                        Add(path, "check-weapon-defaults", id, true);
                    if (w.Damage < 0 || w.ShotsPerSecond < 0 || w.AmmoCost < 0 || w.CardSlotCount < 0 ||
                        w.AmmoCapacity < 0 || (!w.HasInfiniteAmmo && w.AmmoCost > w.AmmoCapacity))
                        Add(path, "invalid-weapon-values", id);
                }
                if (asset is UsableItemInfo u && u.CanUse &&
                    (u.Effects == null || u.Effects.Length == 0 || u.Effects.Any(e => e == null)))
                    Add(path, "missing-effect", id);
                if (asset is WeaponCard or HealItemEffect)
                    foreach (var field in DataBatch.Values(asset).Properties())
                        if (field.Value.Type != JTokenType.String && field.Value.Value<double>() <
                            (field.Name == "projectileCount" ? 1 : 0))
                            Add(path, "invalid-value", field.Name);
            }
        }

        private void ReadDatabase(ScriptableObject db, string path, string field)
        {
            if (db == null)
            {
                Add(path, "missing-database");
                return;
            }
            using var serialized = new SerializedObject(db);
            var list = serialized.FindProperty(field);
            for (int i = 0; i < list.arraySize; i++)
            {
                var asset = list.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableObject;
                if (asset == null) Add(path, "missing-entry", $"{field}[{i}]");
                else if (!Registered.Add(asset)) Add(path, "repeated-entry", Id(asset));
                else if (!All.Contains(asset)) Add(path, "outside-catalog", AssetDatabase.GetAssetPath(asset));
            }
        }

        private void Add(string path, string code, string detail = "", bool warning = false)
        {
            if (warning) warnings++;
            else errors++;
            issues.Add(new { path, code, detail, severity = warning ? "warning" : "error" });
        }
    }
}
