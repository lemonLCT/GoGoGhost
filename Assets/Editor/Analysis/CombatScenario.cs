using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ContentTools;

internal sealed class CombatScenario
{
    public readonly int trials, seed;
    public readonly double hitChance, limitSeconds;
    public readonly Target target;
    private readonly GameDataTools.Catalog catalog;
    private double remainingChecks = 4000000;

    public CombatScenario(JObject request)
    {
        trials = Integer(request, "trials", 1, 512, 1);
        seed = Integer(request, "seed", 0, int.MaxValue, 1);
        hitChance = Number(request, "hitChance", 0, 1, 1);
        limitSeconds = Number(request, "limitSeconds", 0.01, 600, 60);
        target = ReadTarget(Fields(request["target"], "scene", "health", "enemiesPerWave", "waves", "gapSeconds"));
        catalog = new GameDataTools.Catalog();
        Require(catalog.errors == 0, "Check the item and card databases using data validate");
    }

    public static double Number(JObject obj, string key, double min, double max, double? fallback = null)
    {
        var value = obj[key];
        if (value == null && fallback.HasValue) return fallback.Value;
        Require(value?.Type is JTokenType.Float or JTokenType.Integer, "Expected number: " + key);
        double result = value.Value<double>();
        Require(result >= min && result <= max, "Out of range: " + key);
        return result;
    }

    private static int Integer(JObject obj, string key, int min, int max, int fallback)
    {
        if (obj[key] != null) Require(obj[key].Type == JTokenType.Integer, "Expected integer: " + key);
        return (int)Number(obj, key, min, max, fallback);
    }

    internal sealed class Target
    {
        public readonly string scene, enemyPrefab;
        public readonly int enemiesPerWave, waves;
        public readonly float health;
        public readonly double gapSeconds;
        public readonly string[] excludedSceneEnemies;
        [JsonProperty("totalEnemies")]
        public int Count => enemiesPerWave * waves;

        public Target(float health, int enemies, int waves, double gap, string scene = null,
            string prefab = null, string[] excludedSceneEnemies = null)
        {
            Require(health > 0 && health <= 1000000 && enemies >= 1 && enemies <= 500 &&
                    waves >= 1 && waves <= 100 && gap >= 0 && gap <= 600, "Invalid wave configuration");
            this.health = health;
            enemiesPerWave = enemies;
            this.waves = waves;
            gapSeconds = gap;
            this.scene = scene;
            enemyPrefab = prefab;
            this.excludedSceneEnemies = excludedSceneEnemies ?? Array.Empty<string>();
        }
    }

    private static Target ReadTarget(JObject value)
    {
        if (value["scene"] == null)
            return new Target((float)Number(value, "health", 0.01, 1000000),
                Integer(value, "enemiesPerWave", 1, 500, 1), Integer(value, "waves", 1, 100, 1),
                Number(value, "gapSeconds", 0, 600, 0));

        Fields(value, "scene");
        string name = Text(value, "scene");
        Require(name is "Scene_Demo" or "TestScene", "Expected Scene_Demo or TestScene");
        string path = "Assets/Scenes/" + name + ".unity";
        var loaded = SceneManager.GetSceneByPath(path);
        Require(!loaded.IsValid() || !loaded.isDirty, "Save changes to " + name + " before simulating its waves");
        var scene = EditorSceneManager.OpenPreviewScene(path);
        try
        {
            var roots = scene.GetRootGameObjects();
            var spawners = roots.SelectMany(root =>
                root.GetComponentsInChildren<EnemySpawner>()).Where(s => s.enabled).ToArray();
            Require(spawners.Length == 1, "Expected one enabled EnemySpawner in " + name);
            using var serialized = new SerializedObject(spawners[0]);
            var enemy = serialized.FindProperty("enemyPrefab").objectReferenceValue as EnemyBase;
            Require(enemy != null, "Missing enemy prefab in " + name);
            // 场景预放敌人不在 EnemySpawner.currentWaveEnemies 内，不参与刷怪器的清波判断。
            var excluded = roots.SelectMany(root => root.GetComponentsInChildren<EnemyBase>())
                .Where(e => e.enabled).Select(e => e.name).OrderBy(s => s, StringComparer.Ordinal).ToArray();
            return new Target(enemy.MaxHealth, serialized.FindProperty("enemiesPerWave").intValue,
                serialized.FindProperty("totalWaves").intValue, serialized.FindProperty("nextWaveDelay").floatValue,
                path, AssetDatabase.GetAssetPath(enemy), excluded);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private T Registered<T>(string id) where T : ScriptableObject
    {
        var result = catalog.Registered.OfType<T>().SingleOrDefault(asset => GameDataTools.Id(asset) == id);
        Require(result != null, "Unknown or unregistered " + typeof(T).Name + ": " + id);
        Require(!EditorUtility.IsDirty(result), "Unsaved config: " + id);
        return result;
    }

    internal sealed class Stats
    {
        public string label, weapon, path, runtimePrefab, binding, fireMode;
        public string[] cards;
        public float damage, shotsPerSecond, reloadSeconds, damageMultiplier, fireRateMultiplier;
        public int pellets, capacity, cost;
        public bool infinite;
        public JObject set;
        [JsonProperty("burstDps")]
        public double BurstDps => (double)damage * pellets * shotsPerSecond;
        [JsonProperty("sustainedDps")]
        public double SustainedDps
        {
            get
            {
                if (infinite) return BurstDps;
                int shots = capacity / cost;
                double interval = 1d / shotsPerSecond;
                return damage * (double)pellets * shots / ((shots - 1) * interval + Math.Max(interval, reloadSeconds));
            }
        }
    }

    public Stats Build(JToken value, bool candidate)
    {
        var build = Fields(value, "label", "weapon", "cards", "damageMultiplier", "fireRateMultiplier", "set");
        string id = Text(build, "weapon");
        var weapon = Registered<WeaponInfo>(id);
        Require(weapon.WeaponKind is WeaponKind.Gun or WeaponKind.Staff or WeaponKind.Melee,
            "Only direct hits from guns, staves and melee weapons are modeled");
        Require(weapon.ProjectileKind != WeaponProjectileKind.Rocket, "Splash damage is not modeled");
        var patch = build["set"] == null ? new JObject() :
            Fields(build["set"], "damage", "shotsPerSecond", "ammoCapacity", "ammoCost", "projectileCount");
        Require(build["set"] == null || (candidate && patch.HasValues),
            "set is only available on a non-baseline balance candidate");
        var stats = new Stats
        {
            weapon = id, label = build["label"] == null ? id : Text(build, "label"),
            path = AssetDatabase.GetAssetPath(weapon), runtimePrefab = AssetDatabase.GetAssetPath(weapon.RuntimePrefab),
            binding = "configOnly", fireMode = weapon.FireMode.ToString(), set = patch,
            damage = (float)Number(patch, "damage", 0.001, 1000000, weapon.Damage),
            shotsPerSecond = (float)Number(patch, "shotsPerSecond", 0.01, 1000, weapon.ShotsPerSecond),
            damageMultiplier = (float)Number(build, "damageMultiplier", 0.01, 100, 1),
            fireRateMultiplier = (float)Number(build, "fireRateMultiplier", 0.01, 100, 1),
            capacity = Integer(patch, "ammoCapacity", 1, 1000000, weapon.AmmoCapacity),
            cost = Integer(patch, "ammoCost", 1, 1000000, weapon.AmmoCost),
            reloadSeconds = weapon.ReloadDuration, infinite = weapon.HasInfiniteAmmo
        };
        Require(stats.damage > 0 && stats.shotsPerSecond >= 0.01f, "Missing positive damage or shot rate: " + id);
        Require(stats.infinite || (stats.cost > 0 && stats.capacity >= stats.cost), "Invalid finite magazine: " + id);
        if (!weapon.HasConfiguredReloadDuration)
        {
            // 对应 StaffWeapon.StaffReloadDuration 与 MeleeWeapon.ApplyMeleeStats。
            Require(weapon.WeaponKind != WeaponKind.Gun || stats.infinite, "Explicit gun reload duration required");
            stats.reloadSeconds = weapon.WeaponKind == WeaponKind.Staff ? 0.75f : 0f;
        }

        float spread = 0;
        if (weapon.RuntimePrefab)
        {
            var components = weapon.RuntimePrefab.GetComponentsInChildren<WeaponBase>(true);
            Require(components.Length == 1, "Expected one runtime weapon: " + id);
            var component = components[0];
            Require(component.WeaponInfo == weapon || component.WeaponInfo == null, "Mismatched prefab: " + id);
            Require((component is GunWeapon && weapon.WeaponKind == WeaponKind.Gun) ||
                    (component is StaffWeapon && weapon.WeaponKind == WeaponKind.Staff) ||
                    (component is MeleeWeapon && weapon.WeaponKind == WeaponKind.Melee),
                "Weapon kind does not match runtime component: " + id);
            stats.binding = component.WeaponInfo ? "explicit" : "runtimeFallback";
            if (component is GunWeapon)
            {
                using var serialized = new SerializedObject(component);
                spread = serialized.FindProperty("horizontalSpreadAngle").floatValue;
            }
        }
        int count = Integer(patch, "projectileCount", 1, 128, weapon.ProjectileCount);
        Require(count is >= 1 and <= 128 && (count == 1 || spread > 0), "Unsupported or unknown projectile spread");
        var context = new WeaponCardShotContext(Vector3.forward);
        context.SetHorizontalSpread(count, spread);
        JArray cards = build["cards"] == null ? new JArray() : build["cards"] as JArray;
        Require(cards != null && cards.Count <= weapon.CardSlotCount, "Invalid cards or insufficient slots");
        var seen = new HashSet<WeaponCardType>();
        foreach (var token in cards)
        {
            Require(token.Type == JTokenType.String, "Expected a card ID");
            var card = Registered<WeaponCard>(token.Value<string>());
            Require(seen.Add(card.CardType), "Repeated card type: " + card.CardType);
            Require(card is PowerCard or UrgencyCard or SplitCard, "Unsupported card: " + card.Id);
            if (card is SplitCard)
            {
                Require(weapon.WeaponKind != WeaponKind.Melee && patch["projectileCount"] == null,
                    "Split replaces the gun spread and does not apply to melee");
                Require(DataBatch.Values(card).Value<int>("projectileCount") is >= 1 and <= 128, "Invalid split count");
            }
            stats.damage = card.ModifyDamage(stats.damage);
            stats.shotsPerSecond = card.ModifyShotsPerSecond(stats.shotsPerSecond);
            card.ModifyShotContext(context);
        }
        stats.cards = cards.Values<string>().ToArray();
        stats.pellets = context.ProjectileCount;
        stats.damage *= stats.damageMultiplier;
        stats.shotsPerSecond = Mathf.Max(0.01f, stats.shotsPerSecond * stats.fireRateMultiplier);
        Require(stats.damage > 0 && stats.damage <= 100000000 && stats.shotsPerSecond <= 1000 &&
                stats.reloadSeconds >= 0 && stats.reloadSeconds <= 600, "Invalid effective weapon stats");
        remainingChecks -= (Math.Ceiling(limitSeconds * stats.shotsPerSecond) + 1) * trials * stats.pellets;
        Require(remainingChecks >= 0, "Simulation too large. Reduce trials, candidates or duration");
        return stats;
    }
}
