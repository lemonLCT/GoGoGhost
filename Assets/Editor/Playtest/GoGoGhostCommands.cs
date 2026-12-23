using System;
using System.Collections.Generic;
using System.IO;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Session = GoGoGhostPlaySession;

[McpForUnityTool("gogoghost_input")]
public static class GoGoGhostCommands
{
    private static Keyboard keyboard;
    private static Keyboard previousKeyboard;
    private static Key key;
    private static int keyStage;
    private static int clickFrame = -1;
    public static bool Busy => PerformanceProbe.Running || GoGoGhostInput.Busy || keyStage != 0 || Time.frameCount <= clickFrame;

    public static void Release()
    {
        GoGoGhostCombatTrace.Release();
        GoGoGhostScenario.Release();
        PerformanceProbe.Release();
        GoGoGhostInput.Reset();
        InputSystem.onAfterUpdate -= SendKey;
        if (keyboard != null && keyboard.added)
        {
            bool restore = Keyboard.current == keyboard;
            InputSystem.RemoveDevice(keyboard);
            if (restore && previousKeyboard != null && previousKeyboard.added) previousKeyboard.MakeCurrent();
        }
        keyboard = previousKeyboard = null;
        keyStage = 0;
        clickFrame = -1;
    }

    private static void SendKey()
    {
        if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
        // 后台编辑器会过滤排队的键盘事件。动态更新后仅写虚拟键盘，让业务 Update 正常读取按下与释放。
        keyboard.MakeCurrent();
        InputState.Change(keyboard, keyStage == 1 ? new KeyboardState(key) : default, InputUpdateType.Dynamic);
        if (++keyStage == 3)
        {
            keyStage = 0;
            InputSystem.onAfterUpdate -= SendKey;
        }
    }

    // 命中测试和点击共用同一套规则，遮挡、禁用或不可见时不穿透界面。
    public static bool CanClick(Button button, out PointerEventData pointer)
    {
        pointer = null;
        EventSystem events = EventSystem.current;
        Canvas canvas = button.GetComponentInParent<Canvas>();
        if (!events || !canvas || !canvas.isActiveAndEnabled || !button.isActiveAndEnabled ||
            !button.IsInteractable() || (button.TryGetComponent(out CanvasRenderer renderer) && renderer.GetInheritedAlpha() <= 0.01f))
            return false;
        RectTransform rect = (RectTransform)button.transform;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        if (position.x < 0 || position.y < 0 || position.x >= Screen.width || position.y >= Screen.height)
            return false;
        pointer = new PointerEventData(events) { position = position, pressPosition = position,
            button = PointerEventData.InputButton.Left, clickCount = 1, eligibleForClick = true };
        var hits = new List<RaycastResult>();
        events.RaycastAll(pointer, hits);
        if (hits.Count == 0 ||
            ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) != button.gameObject)
            return false;
        pointer.pointerCurrentRaycast = pointer.pointerPressRaycast = hits[0];
        return true;
    }

    public static object HandleCommand(JObject request)
    {
        if (!Session.Controls(request) || Session.Phase != "active" || EditorApplication.isPaused ||
            EditorApplication.isCompiling || Session.NextSequence != request.Value<int>("sequence") || Busy)
            return new ErrorResponse("Wrong session, stale input sequence or editor busy");

        string action = request.Value<string>("action");
        int frames = request.Value<int>("frames");
        float x = request.Value<float>("x");
        float y = request.Value<float>("y");
        float limit = action == "look" ? 90f : 1f;
        if (frames < 1 || frames > 60 || !(Mathf.Abs(x) <= limit && Mathf.Abs(y) <= limit))
            return new ErrorResponse("Expected 1-60 frames and bounded axes");

        if (action == "click")
        {
            string id = request.Value<string>("target");
            Button button = Array.Find(Object.FindObjectsByType<Button>(),
                b => b.GetEntityId().ToString() == id);
            if (!button || !CanClick(button, out var pointer))
                return new ErrorResponse("Button not found, hidden, disabled or obscured");
            Session.AcceptInput();
            clickFrame = Time.frameCount + 1;
            GameObject target = button.gameObject;
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);
        }
        else if (action == "preview")
        {
            string name = request.Value<string>("target");
            var root = Object.FindAnyObjectByType<GameRoot>();
            if (SceneManager.GetActiveScene().name != "MainMenuScene" || !root || !root.UI ||
                Object.FindAnyObjectByType<BasePanel>() || string.IsNullOrEmpty(name) ||
                !PanelRegistry.CreatePanelPaths().TryGetValue(name, out string path) || path != "Generated/" + name)
                return new ErrorResponse("Preview requires a registered generated dialog and an unobstructed main menu");
            var prefab = Resources.Load<GameObject>("Prefabs/Panel/" + path);
            if (!prefab || !(prefab.GetComponent<BasePanel>() is GeneratedDialogPanel))
                return new ErrorResponse("Invalid generated dialog prefab");
            Session.AcceptInput();
            clickFrame = Time.frameCount + 1;
            root.UI.OpenPanel(name);
        }
        else if (action == "escape" || action == "tab")
        {
            if (keyboard == null || !keyboard.added)
            {
                previousKeyboard = Keyboard.current;
                keyboard = InputSystem.AddDevice<Keyboard>();
            }
            Session.AcceptInput();
            key = action == "escape" ? Key.Escape : Key.Tab;
            keyStage = 1;
            InputSystem.onAfterUpdate += SendKey;
        }
        else
        {
            var game = Object.FindAnyObjectByType<GameManager>();
            if (!game || game.CurrentState != GameState.Playing ||
                (action != "move" && action != "look" && action != "fire" && action != "jump"))
                return new ErrorResponse("Gameplay input requires Playing and a known action");
            Session.AcceptInput();
            GoGoGhostInput.Queue(action, new Vector2(x, y), frames, request.Value<bool>("sprint"));
        }

        return new SuccessResponse("Input queued", new { action, frame = Time.frameCount,
            acceptedSequence = Session.NextSequence - 1 });
    }
}

[McpForUnityTool("gogoghost_screenshot")]
public static class GoGoGhostScreenshot
{
    public static object HandleCommand(JObject request)
    {
        if (!Session.Controls(request) || Session.Phase != "active" || EditorApplication.isPaused || PerformanceProbe.Running)
            return new ErrorResponse("An active owned playtest is required");
        string path = Path.Combine(GoGoGhostInput.DirectoryPath, $"frame-{Time.frameCount}-{Guid.NewGuid():N}.png");
        ScreenCapture.CaptureScreenshot(path);
        return new SuccessResponse("Screenshot queued for end of frame", new { path, frame = Time.frameCount });
    }
}
