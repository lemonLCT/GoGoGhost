using System.Linq;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Session = GoGoGhostPlaySession;

[McpForUnityTool("gogoghost_game_state")]
public static class GoGoGhostGameState
{
    private static object Coordinates(Vector3 v) => new { x = v.x, y = v.y, z = v.z };

    private static object Aim(EnemyBase enemy, Camera camera)
    {
        if (!camera || !enemy.TryGetComponent(out Collider hitbox) || !hitbox.enabled) return null;
        var origin = camera.transform.position;
        var direction = hitbox.bounds.center - origin;
        if (direction.sqrMagnitude < 0.0001f) return null;
        var desired = Quaternion.LookRotation(direction).eulerAngles;
        var current = camera.transform.eulerAngles;
        return new
        {
            colliderType = hitbox.GetType().Name, isTrigger = hitbox.isTrigger,
            boundsSize = Coordinates(hitbox.bounds.size),
            yawError = Mathf.DeltaAngle(current.y, desired.y),
            pitchError = Mathf.DeltaAngle(current.x, desired.x),
            crosshairOnCollider = hitbox.Raycast(camera.ViewportPointToRay(new Vector3(0.5f, 0.5f)),
                out _, Mathf.Infinity)
        };
    }

    private static object Describe(Button button)
    {
        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        return new
        {
            id = button.GetEntityId().ToString(),
            name = button.name,
            path = AnimationUtility.CalculateTransformPath(button.transform, null),
            label = text ? text.text : "",
            clickable = GoGoGhostCommands.CanClick(button, out _)
        };
    }

    // 只在收到读取请求时抓取快照。GameRoot.Instance 的 getter 会创建对象，不能在观测时调用。
    public static object HandleCommand(JObject request)
    {
        if (request.Value<string>("root") != Session.Root)
            return new ErrorResponse("Unexpected Unity project");

        bool live = Application.isPlaying;
        GameRoot root = live ? Object.FindAnyObjectByType<GameRoot>() : null;
        PlayerController player = live ? Object.FindAnyObjectByType<PlayerController>() : null;
        WeaponBase weapon = live ? Object.FindAnyObjectByType<PlayerWeaponController>()?.CurrentWeapon : null;
        Power power = live ? Object.FindAnyObjectByType<Power>() : null;
        EnemySpawner spawner = live ? Object.FindAnyObjectByType<EnemySpawner>() : null;
        Camera camera = live ? Camera.main : null;
        var follow = camera ? camera.GetComponent<PlayerCameraFollow>() : null;
        Vector3 origin = player ? player.transform.position : Vector3.zero;
        var enemies = live ? Object.FindObjectsByType<EnemyBase>()
            .Where(e => e.isActiveAndEnabled && e.IsAlive).OrderBy(e => (e.transform.position - origin).sqrMagnitude)
            .ToArray() : System.Array.Empty<EnemyBase>();
        var kills = player ? Object.FindObjectsByType<TMP_Text>()
            .FirstOrDefault(t => t.isActiveAndEnabled && t.name == "KillNums") : null;
        var buttons = live ? Object.FindObjectsByType<Button>() : System.Array.Empty<Button>();

        return new SuccessResponse("GoGoGhost snapshot", new
        {
            pid = Session.Pid, phase = Session.Phase, session = GoGoGhostInput.Session,
            frame = Time.frameCount, scene = SceneManager.GetActiveScene().name,
            sceneSeconds = live ? Time.timeSinceLevelLoad : 0f, hudKillText = kills ? kills.text : null,
            editorPaused = EditorApplication.isPaused, timeScale = Time.timeScale, fixedDeltaTime = Time.fixedDeltaTime,
            busy = GoGoGhostCommands.Busy, nextSequence = Session.NextSequence,
            errors = Session.Errors.ToArray(),
            state = root?.Game?.CurrentState.ToString(), slot = root?.Save?.SelectedSlot,
            player = !player ? null : new
            {
                position = Coordinates(origin), yaw = player.transform.eulerAngles.y,
                health = player.CurrentHealth, maxHealth = player.MaxHealth, alive = player.IsAlive, killCount = player.KillCount,
                grounded = player.TryGetComponent(out CharacterController controller) && controller.isGrounded
            },
            camera = !camera ? null : new
            {
                yaw = camera.transform.eulerAngles.y, pitch = camera.transform.eulerAngles.x,
                sensitivity = follow ? follow.MouseSensitivity : 0f, invertY = follow && follow.InvertY
            },
            weapon = !weapon ? null : new
            {
                name = weapon.WeaponName, ammo = weapon.CurrentAmmoCount, maxAmmo = weapon.MaxAmmoCount,
                infinite = weapon.HasInfiniteAmmo, reloading = weapon.IsReloading, canFire = weapon.CanFire,
                configuredProjectileSpeed = weapon is GunWeapon && weapon.WeaponInfo &&
                    weapon.WeaponInfo.HasConfiguredProjectileSpeed ? weapon.WeaponInfo.ProjectileSpeed : (float?)null
            },
            power = !power ? null : new
            {
                level = power.Level, experience = power.CurrentExperience, required = power.ExperienceToNextLevel,
                ranks = power.CaptureSaveData().UpgradeRanks.ToDictionary(item => item.UpgradeId, item => item.Rank),
                options = power.CurrentOptions.Select(o => new { key = o.Key, name = o.DisplayName }).ToArray()
            },
            wave = !spawner ? null : new { current = spawner.CurrentWave, total = spawner.TotalWaves },
            enemyCount = enemies.Length,
            enemies = enemies.Take(32).Select(e => new
            {
                id = e.GetEntityId().ToString(), name = e.name, type = e.GetType().Name, health = e.CurrentHealth, maxHealth = e.MaxHealth,
                aim = Aim(e, camera),
                navUpdatePosition = e.TryGetComponent(out UnityEngine.AI.NavMeshAgent agent) ? (bool?)agent.updatePosition : null,
                position = Coordinates(e.transform.position),
                distance = Vector3.Distance(origin, e.transform.position)
            }).ToArray(),
            panels = live ? Object.FindObjectsByType<BasePanel>().Where(p => p.isActiveAndEnabled)
                .Select(p => string.IsNullOrEmpty(p.PanelName) ? p.name : p.PanelName)
                .OrderBy(n => n).ToArray() : System.Array.Empty<string>(),
            buttonCount = buttons.Length,
            buttons = buttons.OrderBy(b => b.name).Take(64).Select(Describe).ToArray()
        });
    }
}
