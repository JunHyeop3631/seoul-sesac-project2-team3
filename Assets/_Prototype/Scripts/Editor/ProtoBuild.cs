using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Prototype.Editor
{
    // 프로토타입 윈도우 빌드. 프로토타입 코드는 asmdef 조건(UNITY_EDITOR || DEVELOPMENT_BUILD) 때문에 개발 빌드여야 들어간다.
    // Unity.exe -batchmode -quit -projectPath ... -executeMethod Game.Prototype.Editor.ProtoBuild.Run -buildOut <폴더>
    // API 키(keys.env)는 빌드에 넣지 않는다. 시연 PC에서는 %USERPROFILE%\.config\sogang2\keys.env 에 두고 쓴다.
    public static class ProtoBuild
    {
        [MenuItem("Tools/Game/Prototype/Build Windows (Development)")]
        public static void Run()
        {
            string outDir = Path.GetFullPath("Builds/Prototype_Dev");
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-buildOut") outDir = Path.GetFullPath(args[i + 1]);
            Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { DeskSceneBuilder.ScenePath },
                locationPathName = Path.Combine(outDir, "VoicePhishingProto.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[ProtoBuild] {s.result} {s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:0}s, 오류 {s.totalErrors}, 경고 {s.totalWarnings} -> {outDir}");
            if (File.Exists(Path.Combine(outDir, "keys.env"))) Debug.LogError("[ProtoBuild] 빌드 폴더에 keys.env 가 있음. 배포 전에 지울 것");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
