using System.Collections.Generic;
using System.IO;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace MCPForUnity.Editor.Tools
{
    [InitializeOnLoad]
    [McpForUnityTool("gogoghost_status", AutoRegister = false)]
    public static class GoGoGhostStatus
    {
        // SessionState 跨脚本域重载保留，只在本次 Editor 进程内有效。
        private const string ResultKey = "GoGoGhost.MCP.Compilation";
        private const int ErrorLimit = 20;
        private static readonly List<object> errors = new();
        private static int errorCount;
        private static int warningCount;
        private static int assemblyCount;

        static GoGoGhostStatus()
        {
            CompilationPipeline.compilationStarted += OnStarted;
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyFinished;
            CompilationPipeline.compilationFinished += OnFinished;
        }

        private static void OnStarted(object context)
        {
            errors.Clear();
            errorCount = warningCount = assemblyCount = 0;
            SessionState.EraseString(ResultKey);
        }

        private static void OnAssemblyFinished(string assembly, CompilerMessage[] messages)
        {
            assemblyCount++;
            foreach (CompilerMessage diagnostic in messages)
            {
                if (diagnostic.type == CompilerMessageType.Warning)
                    warningCount++;

                if (diagnostic.type != CompilerMessageType.Error)
                    continue;

                errorCount++;
                if (errors.Count < ErrorLimit)
                {
                    errors.Add(new
                    {
                        assembly = Path.GetFileName(assembly),
                        diagnostic.file, diagnostic.line, diagnostic.column, diagnostic.message
                    });
                }
            }
        }

        private static void OnFinished(object context)
        {
            var result = new
            {
                id = System.Guid.NewGuid().ToString("N"),
                assemblyCount, errorCount, warningCount, errors,
                errorsTruncated = errorCount > errors.Count
            };
            SessionState.SetString(ResultKey, JsonConvert.SerializeObject(result));
        }

        public static bool TestsRunning => TestRunStatus.IsRunning || TestJobManager.HasRunningJob;
        public static bool HasDirtyScene => TestRunnerService.HasDirtyScene();

        public static object HandleCommand(JObject parameters)
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            var package = PackageInfo.FindForAssembly(typeof(GoGoGhostStatus).Assembly);
            string result = SessionState.GetString(ResultKey, "");
            return new SuccessResponse("GoGoGhost Editor", new
            {
                projectRoot = Directory.GetParent(Application.dataPath).FullName,
                unityVersion = Application.unityVersion,
                processId = process.Id,
                pluginVersion = package.version,
                pluginSource = package.source.ToString(),
                isCompiling = EditorApplication.isCompiling,
                isUpdating = EditorApplication.isUpdating,
                isPlaying = EditorApplication.isPlayingOrWillChangePlaymode,
                hasDirtyScene = HasDirtyScene,
                testsRunning = TestsRunning,
                currentJobId = TestJobManager.CurrentJobId,
                compilationFailed = EditorUtility.scriptCompilationFailed,
                lastCompilation = result.Length == 0 ? null : JObject.Parse(result)
            });
        }
    }
}
