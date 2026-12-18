using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;

internal static class ContentTools
{
    public static object Run(JObject request, Func<string, JObject, string, object> execute)
    {
        try
        {
            Require(GoGoGhostPlaySession.Matches(request), "Wrong project or process");
            Require(!EditorApplication.isPlayingOrWillChangePlaymode && !GoGoGhostPlaySession.Owned &&
                    !EditorApplication.isCompiling && !EditorApplication.isUpdating &&
                    !EditorUtility.scriptCompilationFailed && !GoGoGhostStatus.TestsRunning,
                "Wait for an idle, successfully compiled Edit Mode session");
            string action = request.Value<string>("action");
            if (action == "apply")
                Require(!GoGoGhostStatus.HasDirtyScene && PrefabStageUtility.GetCurrentPrefabStage() == null,
                    "Finish editing the scene or Prefab Stage before apply");

            string json = request.Value<string>("payload") ?? "{}";
            Require(json.Length <= 65536, "Payload exceeds 64 KiB");
            var payload = JObject.Parse(json, new JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            return new SuccessResponse("GoGoGhost content", execute(action, payload, request.Value<string>("digest")));
        }
        catch (Exception error)
        {
            return new ErrorResponse(error.Message);
        }
    }

    public static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static JObject Fields(JToken value, params string[] allowed)
    {
        var obj = value as JObject;
        Require(obj != null, "Expected a JSON object");
        foreach (var field in obj.Properties())
            Require(allowed.Contains(field.Name), "Unknown field: " + field.Name);
        return obj;
    }

    public static string Text(JObject obj, string field, int max = 64)
    {
        var value = obj[field];
        Require(value?.Type == JTokenType.String, "Expected text: " + field);
        string result = value.Value<string>();
        Require(!string.IsNullOrWhiteSpace(result) && result.Length <= max && result.Trim() == result &&
                !result.Any(c => char.IsControl(c) && c != '\n'), "Invalid text: " + field);
        return result;
    }

    public static JArray List(JObject obj, string field, int max)
    {
        var values = obj[field] as JArray;
        Require(values != null && values.Count >= 1 && values.Count <= max,
            $"Expected 1 to {max} entries in {field}");
        return values;
    }

    // 绑定进程、请求、预览和依赖快照。写入前重新构建预览，拒绝过期请求。
    public static string Preview(string tool, string action, string digest, JObject payload, object plan, object baseline)
    {
        Require(action == "plan" || action == "apply", "Expected plan or apply");
        var body = new { tool, GoGoGhostPlaySession.Root, GoGoGhostPlaySession.Pid, payload, plan, baseline };
        using var sha = SHA256.Create();
        string hash = Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(body))));
        if (action == "apply") Require(hash == digest, "Missing or stale digest. Review a new plan");
        return hash;
    }

    public static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();

    public static void CheckNewPath(string path)
    {
        Require(!File.Exists(path) && !Directory.Exists(path) && !File.Exists(path + ".meta") &&
                string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets)),
            "Target already exists: " + path);
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        Require(slash > 0, "Invalid asset folder");
        string parent = path[..slash];
        EnsureFolder(parent);
        CheckNewPath(path);
        string guid = AssetDatabase.CreateFolder(parent, path[(slash + 1)..]);
        Require(AssetDatabase.GUIDToAssetPath(guid) == path, "Cannot create " + path);
    }
}
