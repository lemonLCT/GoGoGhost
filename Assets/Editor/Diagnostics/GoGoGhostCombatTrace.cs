using System.Collections.Generic;
using System.Linq;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using Session = GoGoGhostPlaySession;

[McpForUnityTool("gogoghost_combat_trace")]
public static class GoGoGhostCombatTrace
{
    private static Recorder recorder;

    public static void Release()
    {
        if (CombatTelemetry.Observer == recorder) CombatTelemetry.Observer = null;
        recorder = null;
    }

    public static object HandleCommand(JObject request)
    {
        if (!Session.Controls(request) || Session.Phase != "active")
            return new ErrorResponse("An owned play session is required");
        string action = request.Value<string>("action");
        int sequence = request.Value<int>("sequence");
        if (action == "start")
        {
            if (!GoGoGhostScenario.CanPrepare(request) || CombatTelemetry.Observer != null || recorder != null)
                return new ErrorResponse("Expected idle gameplay, next sequence and no running trace");
            var enemy = Object.FindObjectsByType<EnemyBase>().FirstOrDefault(e => e.IsAlive &&
                e.isActiveAndEnabled && e.GetEntityId().ToString() == request.Value<string>("target"));
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (!player || !player.IsAlive || !enemy || !enemy.TryGetComponent(out Collider body) || !body.enabled)
                return new ErrorResponse("Missing live player or target collider");
            recorder = new Recorder(sequence, player, enemy, body);
            CombatTelemetry.Observer = recorder;
            Session.AcceptInput();
        }
        else if (action is not ("read" or "stop") || recorder == null || sequence != recorder.Sequence)
            return new ErrorResponse("Read/stop requires the sequence of your trace start");

        string requested = request.Value<string>("target");
        if (!string.IsNullOrEmpty(requested) && requested != recorder.Target)
            return new ErrorResponse("Target does not match the active trace");
        var result = recorder.Snapshot();
        if (action == "stop") Release();
        return new SuccessResponse("Combat trace " + action, result);
    }

    private sealed class Shot
    {
        public int index, frame, crossingFrame, impactFrame, damageFrame;
        public bool aimOnTarget, selectedTarget, pathCrossedTarget, hitTarget;
        public string selected, impact, source;
        public float speed, stepAtCrossing, damage;
        public float[] origin, direction;
    }

    private sealed class Recorder : ICombatObserver
    {
        private const int Limit = 96;
        private readonly Transform owner;
        private readonly Collider body;
        private readonly EnemyBase target;
        private readonly string id;
        private readonly float initial;
        private readonly List<Shot> shots = new();
        private readonly Dictionary<Projectile, Shot> live = new();
        private int aimFrame = -1;
        private bool onTarget, selectedTarget, overflow, credited;
        private string selected;
        private Shot pending;
        private float health, otherDamage;
        private int deaths;
        public int Sequence { get; }
        public string Target => id;

        public Recorder(int sequence, PlayerController player, EnemyBase enemy, Collider hitbox)
        {
            Sequence = sequence;
            owner = player.transform.root;
            target = enemy;
            id = target.GetEntityId().ToString();
            body = hitbox;
            initial = health = target.CurrentHealth;
        }

        public object Snapshot() => new
        {
            session = GoGoGhostInput.Session, pid = Session.Pid, sequence = Sequence, frame = Time.frameCount,
            target = id, initial, health, otherDamage, deaths, credited, overflow, shots = shots.ToArray()
        };

        public void Aim(Ray ray, Collider chosen, Transform shooter)
        {
            if (owner != shooter) return;
            aimFrame = Time.frameCount;
            onTarget = body && body.enabled && body.Raycast(ray, out _, Mathf.Infinity);
            selectedTarget = body && chosen == body;
            selected = chosen ? chosen.name : null;
        }

        private static float[] Position(Vector3 value) => new[] { value.x, value.y, value.z };

        public void Launch(Projectile projectile, Transform shooter, float speed)
        {
            if (shooter != owner) return;
            if (shots.Count >= Limit)
            {
                overflow = true;
                live.Remove(projectile);
                return;
            }
            // 对象池会复用同一实例。每次初始化都分配新的发射序号。
            bool aimed = aimFrame == Time.frameCount;
            var shot = new Shot
            {
                index = shots.Count + 1, frame = Time.frameCount,
                aimOnTarget = aimed && onTarget, selectedTarget = aimed && selectedTarget,
                selected = aimed ? selected : null, speed = speed,
                origin = Position(projectile.transform.position), direction = Position(projectile.transform.forward)
            };
            shots.Add(shot);
            live[projectile] = shot;
        }

        public void Travel(Projectile projectile, Vector3 start, Vector3 movement)
        {
            // 单独测量本次拟移动线段是否与靶体相交，不能用它代替真实碰撞回调。
            if (!live.TryGetValue(projectile, out var shot) || shot.pathCrossedTarget || deaths != 0 ||
                !body || !body.enabled || movement.sqrMagnitude <= 0) return;
            if (!body.Raycast(new Ray(start, movement), out _, movement.magnitude)) return;
            shot.pathCrossedTarget = true;
            shot.crossingFrame = Time.frameCount;
            shot.stepAtCrossing = movement.magnitude;
        }

        public void Impact(Projectile projectile, Collider collider, string source)
        {
            pending = null;
            if (!live.TryGetValue(projectile, out var shot) || shot.hitTarget) return;
            shot.impact = collider.name;
            shot.impactFrame = Time.frameCount;
            shot.source = source;
            shot.hitTarget = collider == body;
            if (shot.hitTarget) pending = shot;
        }

        public void Damage(EnemyBase enemy, float previousHealth, GameObject instigator)
        {
            if (enemy != target || deaths != 0) return;
            health = enemy.CurrentHealth;
            if (pending != null && pending.impactFrame == Time.frameCount && instigator && instigator.transform.root == owner)
            {
                pending.damage += previousHealth - health;
                pending.damageFrame = Time.frameCount;
            }
            else otherDamage += previousHealth - health;
            pending = null;
        }

        public void Death(EnemyBase enemy, GameObject instigator)
        {
            if (enemy != target) return;
            deaths++;
            credited = instigator && instigator.transform.root == owner;
        }
    }
}
