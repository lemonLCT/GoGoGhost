using System.Collections.Generic;
using System.Linq;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Session = GoGoGhostPlaySession;

[McpForUnityTool("gogoghost_scenario")]
public static class GoGoGhostScenario
{
    private static readonly List<(EnemyBase target, NavMeshAgent agent)> detached = new();

    // 在空中摆放靶位时暂时断开导航位置同步，避免池中的同一实例在下一波仍停在原地。
    private static void DetachWhileStunned(EnemyBase target)
    {
        if (!target.TryGetComponent(out NavMeshAgent agent) || !agent.updatePosition) return;
        agent.updatePosition = false;
        if (detached.Count == 0) EditorApplication.update += RestoreFinished;
        detached.Add((target, agent));
    }

    private static void RestoreFinished()
    {
        for (int i = detached.Count - 1; i >= 0; i--)
        {
            var (target, agent) = detached[i];
            if (target && target.isActiveAndEnabled && target.IsAlive && target.Status.IsStunned) continue;
            if (agent) agent.updatePosition = true;
            detached.RemoveAt(i);
        }
        if (detached.Count == 0) EditorApplication.update -= RestoreFinished;
    }

    public static void Release()
    {
        EditorApplication.update -= RestoreFinished;
        foreach (var (_, agent) in detached)
            if (agent) agent.updatePosition = true;
        detached.Clear();
    }

    public static bool CanPrepare(JObject request) =>
        Session.Controls(request) && Session.Phase == "active" && !EditorApplication.isPaused &&
        !EditorApplication.isCompiling && !EditorApplication.isUpdating && Session.Errors.Count == 0 &&
        !GoGoGhostCommands.Busy && Time.timeScale > 0 &&
        SceneManager.GetActiveScene().name == "Scene_Demo" &&
        request.Value<int>("sequence") == Session.NextSequence &&
        Object.FindAnyObjectByType<GameRoot>()?.Game?.CurrentState == GameState.Playing;

    public static object HandleCommand(JObject request)
    {
        if (!CanPrepare(request) || CombatTelemetry.Observer != null)
            return new ErrorResponse("Expected idle owned Scene_Demo gameplay, next sequence and no current trace");

        string kind = request.Value<string>("enemy");
        float distance = request.Value<float>("distance");
        float offset = request.Value<float>("offset");
        if (kind is not ("flying" or "melee") || !(distance >= 4 && distance <= 30) || !(Mathf.Abs(offset) <= 0.45f))
            return new ErrorResponse("Choose flying/melee, 4-30 m from camera and horizontal offset within ±0.45 m");

        var enemies = Object.FindObjectsByType<EnemyBase>().Where(e => e.isActiveAndEnabled && e.IsAlive).ToArray();
        var target = enemies.Where(e => kind == "flying" ? e is FlyingRangedEnemy : e is BasicMeleeEnemy)
            .OrderBy(e => e.GetEntityId().ToString()).FirstOrDefault();
        var player = Object.FindAnyObjectByType<PlayerController>();
        var weapons = Object.FindAnyObjectByType<PlayerWeaponController>();
        var camera = Camera.main;
        if (!camera || !player || !player.IsAlive || !weapons || !weapons.CurrentWeapon || !target ||
            !target.TryGetComponent(out Collider body) || !body.enabled)
            return new ErrorResponse("No live player, weapon, camera or requested enemy in this wave");

        string weapon = request.Value<string>("weapon");
        var cards = request["cards"] as JArray ?? new JArray();
        var data = Object.FindAnyObjectByType<GameRoot>().Data;
        WeaponSaveData loadout = null;
        if (!string.IsNullOrEmpty(weapon) || cards.Count != 0)
        {
            if (string.IsNullOrEmpty(weapon) || !data.TryGetItem(weapon, out var item) ||
                item is not WeaponInfo info || !info.RuntimePrefab ||
                !info.RuntimePrefab.GetComponentInChildren<GunWeapon>(true) || cards.Count > info.CardSlotCount)
                return new ErrorResponse("Expected registered gun with runtime prefab and enough card slots");
            var slots = new List<WeaponCardSlotSave>();
            var types = new HashSet<WeaponCardType>();
            foreach (var token in cards)
            {
                if (token.Type != JTokenType.String || !data.TryGetWeaponCard((string)token, out var card) ||
                    !types.Add(card.CardType))
                    return new ErrorResponse("Unknown card or duplicate card type");
                slots.Add(new WeaponCardSlotSave(slots.Count, card.Id));
            }
            loadout = new WeaponSaveData(weapon, info.AmmoCapacity, slots, new List<string>());
        }

        Session.AcceptInput();
        if (loadout != null)
        {
            weapons.RestoreSaveData(loadout, data);
            WeaponSaveData actual = weapons.CaptureSaveData();
            if (actual.WeaponId != weapon || !actual.EquippedCards.Select(c => c.CardId)
                    .SequenceEqual(loadout.EquippedCards.Select(c => c.CardId)))
                return new ErrorResponse("Loadout was not applied exactly. Stop this session");
        }
        // 复用本波的真实实体与伤害路径。只在隔离试玩里用已有眩晕状态固定靶位。
        foreach (var enemy in enemies) enemy.ApplyStun(90f);
        DetachWhileStunned(target);
        Transform view = camera.transform;
        Vector3 center = view.position + view.forward * distance + view.right * offset;
        target.transform.position += center - body.bounds.center;
        Physics.SyncTransforms();
        return new SuccessResponse("Placed live target for 90 simulated seconds", new
        {
            pid = Session.Pid, session = GoGoGhostInput.Session, sequence = Session.NextSequence - 1,
            frame = Time.frameCount, id = target.GetEntityId().ToString(), name = target.name,
            enemy = kind, distance, offset, isTrigger = body.isTrigger, health = target.CurrentHealth,
            weapon = weapons.CurrentWeapon.WeaponName, loadout = weapons.CaptureSaveData().WeaponId,
            cards = weapons.CaptureSaveData().EquippedCards.Select(c => c.CardId).ToArray(),
            wave = Object.FindAnyObjectByType<EnemySpawner>()?.CurrentWave,
            expiresAt = Time.timeSinceLevelLoad + 90f
        });
    }
}
