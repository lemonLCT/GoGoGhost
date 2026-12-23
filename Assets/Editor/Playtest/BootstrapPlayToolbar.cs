using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

[InitializeOnLoad]
internal static class BootstrapPlayToolbar
{
    private const string ToolbarPath = "GoGoGhost/启动游戏";
    private const string BootstrapPath = "Assets/Scenes/Bootstrap.unity";
    private const string PreviousSceneKey = "GoGoGhost.Toolbar.PreviousStartScene";

    static BootstrapPlayToolbar()
    {
        if (!Application.isBatchMode)
            EditorApplication.update += ShowButton;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void ShowButton()
    {
        EditorApplication.update -= ShowButton;
        // Unity 6.4 默认隐藏新注册的自定义工具栏项，等布局恢复后只开启本项目的按钮。
        foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
        {
            if (!window.TryGetOverlay(ToolbarPath, out var overlay)) continue;
            overlay.displayed = true;

            var root = overlay.rootVisualElement;
            root.RegisterCallback<GeometryChangedEvent>(OnButtonGeometryChanged);
            AlignButton(root, root.layout.width);
            return;
        }
    }

    private static void OnButtonGeometryChanged(GeometryChangedEvent evt)
    {
        if (evt.newRect.width != evt.oldRect.width)
            AlignButton((VisualElement)evt.target, evt.newRect.width);
    }

    private static void AlignButton(VisualElement root, float width)
    {
        // Unity 重建工具栏时会重置 position。用左右边距抵消按钮宽度，让原生三键独立居中。
        const float gap = 3f;
        root.style.marginRight = gap;
        root.style.marginLeft = -width - gap;
    }

    // Unity 只为集合返回值创建按钮组，配合 PlayMode 样式才能跟随原生播放键的配色。
    [MainToolbarElement(ToolbarPath, ussName = "PlayMode",
        defaultDockPosition = MainToolbarDockPosition.Middle, defaultDockIndex = -1)]
    public static IEnumerable<MainToolbarElement> CreateButton()
    {
        bool playing = EditorApplication.isPlayingOrWillChangePlaymode;
        var icon = EditorGUIUtility.IconContent(playing ? "StopButton" : "PlayButton").image as Texture2D;
        var content = new MainToolbarContent(playing ? "停止游戏" : "启动游戏", icon,
            playing ? "停止运行，返回编辑场景" : "从 Bootstrap 启动，停止后返回当前场景");
        yield return new MainToolbarToggle(content, playing, OnPlayToggled);
    }

    private static void OnPlayToggled(bool play)
    {
        if (!play)
        {
            EditorApplication.ExitPlaymode();
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || EditorUtility.scriptCompilationFailed)
        {
            MainToolbar.Refresh(ToolbarPath);
            return;
        }

        var bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapPath);
        if (!bootstrap)
        {
            Debug.LogError($"无法启动游戏，找不到场景 {BootstrapPath}");
            MainToolbar.Refresh(ToolbarPath);
            return;
        }

        // 进入播放时可能重载脚本域，用 SessionState 保留原生 Play 的启动设置。
        SessionState.SetString(PreviousSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        EditorSceneManager.playModeStartScene = bootstrap;
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
            RestoreStartScene();
        MainToolbar.Refresh(ToolbarPath);
    }

    private static void RestoreStartScene()
    {
        string previous = SessionState.GetString(PreviousSceneKey, "-");
        if (previous == "-") return;

        SessionState.EraseString(PreviousSceneKey);
        if (AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) == BootstrapPath)
            EditorSceneManager.playModeStartScene = previous.Length == 0
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
    }
}
