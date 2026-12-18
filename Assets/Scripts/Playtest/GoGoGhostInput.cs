#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// 只在受管试玩期间替换旧 Input 读数。正常编辑器操作和发布版继续使用 Unity 输入。
public static class GoGoGhostInput
{
    public const string SessionKey = "GoGoGhost.Playtest.Session";
    public static string Session => SessionState.GetString(SessionKey, "");
    public static string DirectoryPath => Path.Combine(
        Directory.GetParent(Application.dataPath).FullName, ".ai-cache", "playtests", Session);

    private static bool active;
    private static string action;
    private static Vector2 axes;
    private static bool sprint;
    private static int firstFrame;
    private static int releaseFrame;

    public static bool Busy => active && Time.frameCount <= releaseFrame;
    private static bool Down => Time.frameCount == firstFrame;
    private static bool Held => Time.frameCount >= firstFrame && Time.frameCount < releaseFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        Reset();
        active = Session.Length != 0;
    }

    public static void Reset()
    {
        active = false;
        action = null;
        firstFrame = releaseFrame = -1;
    }

    public static void Queue(string command, Vector2 value, int frames, bool run)
    {
        action = command;
        axes = value;
        sprint = run;
        // 在下一整帧开始，避免 MCP 抵达时本帧的 Update 已经执行。
        firstFrame = Time.frameCount + 1;
        releaseFrame = firstFrame + frames;
    }

    public static float GetAxisRaw(string axis)
    {
        if (!active) return Input.GetAxisRaw(axis);
        if (!Held || action != "move") return 0;
        return axis == "Horizontal" ? axes.x : axes.y;
    }

    public static float GetAxis(string axis)
    {
        if (!active) return Input.GetAxis(axis);
        if (!Down || action != "look") return 0;
        return axis == "Mouse X" ? axes.x : axes.y;
    }

    public static bool GetButtonDown(string button) =>
        active ? Down && action == "jump" && button == "Jump" : Input.GetButtonDown(button);

    public static bool GetKeyDown(KeyCode key) =>
        active ? Down && action == "jump" && key == KeyCode.Space : Input.GetKeyDown(key);

    public static bool GetKey(KeyCode key) =>
        active ? Held && action == "move" && sprint && key == KeyCode.LeftShift : Input.GetKey(key);

    public static bool GetMouseButtonDown(int button) =>
        active ? Down && action == "fire" && button == 0 : Input.GetMouseButtonDown(button);

    public static bool GetMouseButtonUp(int button) =>
        active ? Time.frameCount == releaseFrame && action == "fire" && button == 0 : Input.GetMouseButtonUp(button);
}
#endif
