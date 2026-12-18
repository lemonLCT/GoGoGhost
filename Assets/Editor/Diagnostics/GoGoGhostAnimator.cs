using System.Collections.Generic;
using System.Linq;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
using Session = GoGoGhostPlaySession;

[McpForUnityTool("gogoghost_animator")]
public static class GoGoGhostAnimator
{
    private static IEnumerable<AnimatorState> States(AnimatorStateMachine graph)
    {
        foreach (var state in graph.states) yield return state.state;
        foreach (var child in graph.stateMachines)
            foreach (var state in States(child.stateMachine)) yield return state;
    }

    public static object HandleCommand(JObject request)
    {
        if (!Session.Controls(request) || Session.Phase != "active" || EditorApplication.isCompiling)
            return new ErrorResponse("Runtime inspection requires the owning active playtest");
        string id = request.Value<string>("target");
        var enemy = Object.FindObjectsByType<EnemyBase>().FirstOrDefault(e => e.GetEntityId().ToString() == id);
        if (!enemy) return new ErrorResponse("Unknown enemy ID");
        MonoBehaviour driver = enemy is FlyingRangedEnemy
            ? enemy.GetComponentInChildren<FlyingRangedAnimatorDriver>(true)
            : enemy.GetComponentInChildren<EnemyMeleeAnimatorDriver>(true);
        if (!driver) return new ErrorResponse("Expected a flying or melee animator driver");

        using var serialized = new SerializedObject(driver);
        var animator = serialized.FindProperty("animator")?.objectReferenceValue as Animator;
        if (!animator) animator = driver.GetComponentInChildren<Animator>(true);
        if (!animator || !animator.isInitialized || !animator.runtimeAnimatorController || animator.layerCount == 0)
            return new ErrorResponse("Animator missing or uninitialized");
        var runtime = animator.runtimeAnimatorController;
        var controller = (runtime is AnimatorOverrideController wrapper ? wrapper.runtimeAnimatorController : runtime)
            as AnimatorController;
        if (!controller || controller.layers.Length == 0)
            return new ErrorResponse("Cannot inspect the active controller graph");

        var layer = controller.layers[0];
        var states = States(layer.stateMachine).ToArray();
        var missing = new List<string>();
        var bindings = new List<object>();
        var current = animator.GetCurrentAnimatorStateInfo(0);
        var property = serialized.GetIterator();
        while (property.NextVisible(true))
        {
            if (property.propertyType != SerializedPropertyType.String || !property.name.EndsWith("StateName")) continue;
            string value = property.stringValue;
            // 与两种敌人驱动的 Base Layer 全路径和短名称回退一致。
            bool found = !string.IsNullOrWhiteSpace(value) &&
                (animator.HasState(0, Animator.StringToHash("Base Layer." + value)) ||
                 animator.HasState(0, Animator.StringToHash(value)));
            if (!found) missing.Add(property.name);
            bindings.Add(new { field = property.name, state = value, found });
        }
        return new SuccessResponse("Read-only animator inspection", new
        {
            pid = Session.Pid, session = GoGoGhostInput.Session, target = id, frame = Time.frameCount,
            driver = driver.GetType().Name, controller = AssetDatabase.GetAssetPath(runtime),
            layer = layer.name, defaultState = layer.stateMachine.defaultState?.name,
            states = states.Select(s => new { s.name, motion = s.motion ? s.motion.name : null,
                transitions = s.transitions.Length }).ToArray(),
            parameters = controller.parameters.Select(p => new { p.name, type = p.type.ToString() }).ToArray(),
            current = states.FirstOrDefault(s => Animator.StringToHash(s.name) == current.shortNameHash)?.name,
            current.normalizedTime, transitioning = animator.IsInTransition(0), animator.speed,
            bindings = bindings.ToArray(), missing = missing.ToArray()
        });
    }
}
