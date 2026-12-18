using System;
using System.Collections.Generic;
using System.IO;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
[McpForUnityTool("gogoghost_play_session")]
public static class GoGoGhostPlaySession
{
    private const string StartupScene = "Assets/Scenes/Bootstrap.unity";
    private const string PreviousScene = "GoGoGhost.Playtest.StartScene";
    private const string SequenceKey = "GoGoGhost.Playtest.Sequence";
    private const string ExpiryKey = "GoGoGhost.Playtest.Expiry";
    private const string BackgroundKey = "GoGoGhost.Playtest.Background";
    private const string StoppingKey = "GoGoGhost.Playtest.Stopping";
    private static readonly List<string> errors = new();
    public static IReadOnlyList<string> Errors => errors;
    public static int NextSequence => SessionState.GetInt(SequenceKey, 1);
    public static string Root => Directory.GetParent(Application.dataPath).FullName;
    public static int Pid { get; }

    private static int ReadPid()
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        return process.Id;
    }
    public static bool Owned => GoGoGhostInput.Session.Length > 0;
    public static string Phase => !Owned ? (EditorApplication.isPlaying ? "external" : "idle")
        : SessionState.GetBool(StoppingKey, false) ? "stopping"
        : EditorApplication.isPlaying && Application.isPlaying ? "active" : "starting";

    static GoGoGhostPlaySession()
    {
        Pid = ReadPid();
        EditorApplication.playModeStateChanged += OnModeChanged;
        if (Owned) Watch();
    }

    public static bool Matches(JObject request) =>
        request.Value<int>("pid") == Pid && request.Value<string>("root") == Root;

    public static bool Controls(JObject request) =>
        Matches(request) && Owned && request.Value<string>("session") == GoGoGhostInput.Session;

    public static void AcceptInput()
    {
        SessionState.SetInt(SequenceKey, NextSequence + 1);
        Renew();
    }

    private static void Renew() =>
        SessionState.SetFloat(ExpiryKey, (float)EditorApplication.timeSinceStartup + 180f);

    private static void Watch()
    {
        Application.logMessageReceived -= OnLog;
        Application.logMessageReceived += OnLog;
        EditorApplication.update -= Expire;
        EditorApplication.update += Expire;
    }

    private static void OnLog(string text, string trace, LogType type)
    {
        if (errors.Count == 10 || type == LogType.Log || type == LogType.Warning) return;
        string detail = text + "\n" + trace;
        errors.Add(detail.Substring(0, Math.Min(detail.Length, 640)));
    }

    private static void Expire()
    {
        if (EditorApplication.timeSinceStartup < SessionState.GetFloat(ExpiryKey, 0)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) Stop();
        else Clear();
    }

    private static void OnModeChanged(PlayModeStateChange state)
    {
        if (!Owned) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            RestoreStartScene();
            // Codex 接管输入后 Game View 可能失去焦点。只在本次试玩内保持帧推进。
            SessionState.SetBool(BackgroundKey, Application.runInBackground);
            Application.runInBackground = true;
        }
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            Application.runInBackground = SessionState.GetBool(BackgroundKey, Application.runInBackground);
            SessionState.EraseBool(BackgroundKey);
            SessionState.SetBool(StoppingKey, true);
            GoGoGhostCommands.Release();
        }
        if (state == PlayModeStateChange.EnteredEditMode) Clear();
    }

    private static void RestoreStartScene()
    {
        string previous = SessionState.GetString(PreviousScene, "-");
        if (previous == "-") return;
        if (AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) == StartupScene)
            EditorSceneManager.playModeStartScene = previous.Length == 0
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        SessionState.EraseString(PreviousScene);
    }

    private static void Clear()
    {
        RestoreStartScene();
        EditorApplication.update -= Expire;
        Application.logMessageReceived -= OnLog;
        GoGoGhostCommands.Release();
        SessionState.EraseString(GoGoGhostInput.SessionKey);
        SessionState.EraseInt(SequenceKey);
        SessionState.EraseFloat(ExpiryKey);
        SessionState.EraseBool(StoppingKey);
        errors.Clear();
    }

    private static void Stop()
    {
        SessionState.SetBool(StoppingKey, true);
        GoGoGhostCommands.Release();
        EditorApplication.ExitPlaymode();
    }

    public static object HandleCommand(JObject request)
    {
        if (!Matches(request)) return new ErrorResponse("Wrong project or process");
        string session = request.Value<string>("session");
        string action = request.Value<string>("action");
        if (action == "stop")
        {
            if (!Controls(request)) return new ErrorResponse("Not the owning playtest session");
            Stop();
            return new SuccessResponse("Stopping", new { session, phase = "stopping" });
        }
        if (action != "start" || !Guid.TryParseExact(session, "N", out _))
            return new ErrorResponse("Expected start with a fresh 32-character UUID");
        if (Owned || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            EditorApplication.isUpdating || EditorUtility.scriptCompilationFailed ||
            GoGoGhostStatus.HasDirtyScene || GoGoGhostStatus.TestsRunning ||
            PrefabStageUtility.GetCurrentPrefabStage() != null)
            return new ErrorResponse("Editor busy, in prefab mode, dirty or not compiled");

        SceneAsset bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartupScene);
        if (!bootstrap || Directory.Exists(Path.Combine(Root, ".ai-cache", "playtests", session)))
            return new ErrorResponse("Missing Bootstrap scene or session already used");

        // playModeStartScene 仅影响本次运行，保留用户原先打开的场景和启动项。
        SessionState.SetString(PreviousScene, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetString(GoGoGhostInput.SessionKey, session);
        try
        {
            Directory.CreateDirectory(GoGoGhostInput.DirectoryPath);
            EditorSceneManager.playModeStartScene = bootstrap;
            Renew();
            Watch();
            EditorApplication.EnterPlaymode();
            return new SuccessResponse("Starting", new { session, phase = "starting" });
        }
        catch
        {
            Clear();
            throw;
        }
    }
}
