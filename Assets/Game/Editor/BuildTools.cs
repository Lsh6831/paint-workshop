using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PaintWorkshop.EditorTools
{
    static class BuildTools
    {
        const string MainScene = "Assets/Game/Scenes/Main.unity";
        const string ApkPath = "Builds/PaintWorkshop.apk";
        const string LogPath = "Logs/paint_build.txt";
        const string PendingKey = "PaintWorkshop.AndroidBuildPending";

        internal static bool IsPending => SessionState.GetBool(PendingKey, false);

        [MenuItem("Paint Workshop/Android APK 빌드")]
        internal static void BuildApk()
        {
            try
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    throw new InvalidOperationException("편집 모드에서 APK를 빌드하세요.");
                if (IsPending) return;
                if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
                {
                    BuildAndroid();
                    return;
                }

                SessionState.SetBool(PendingKey, true);
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Android 빌드 타깃으로 전환하지 못했습니다.");
                SchedulePendingBuild();
            }
            catch (Exception error)
            {
                SessionState.SetBool(PendingKey, false);
                WriteSummary("Failed", 0, 1, error.ToString());
            }
        }

        [InitializeOnLoadMethod]
        static void SchedulePendingBuild()
        {
            if (!IsPending) return;
            EditorApplication.update -= ResumeBuild;
            EditorApplication.update += ResumeBuild;
        }

        static void ResumeBuild()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= ResumeBuild;
            SessionState.SetBool(PendingKey, false);
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) BuildApk();
            else WriteSummary("Failed", 0, 1, "Android 빌드 타깃으로 전환하지 못했습니다.");
        }

        static void BuildAndroid()
        {
            UpgradeMain();
            PlayerSettings.companyName = "PaintWorkshop";
            PlayerSettings.productName = "물감 공방";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.paintworkshop.proto");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            var libs = Path.Combine(EditorApplication.applicationContentsPath,
                "PlaybackEngines/AndroidPlayer/Variations/il2cpp/Release/Libs");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 |
                (File.Exists(Path.Combine(libs, "x86_64/libunity.so")) &&
                    Enum.TryParse("X86_64", true, out AndroidArchitecture x64) ? x64 : AndroidArchitecture.ARMv7);
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            var summary = report.summary;
            var details = new StringBuilder();
            foreach (var step in report.steps)
            foreach (var message in step.messages)
                if (message.type == LogType.Error || message.type == LogType.Exception || message.type == LogType.Assert)
                    details.AppendLine(message.content);
            bool succeeded = summary.result == BuildResult.Succeeded && File.Exists(ApkPath);
            long bytes = succeeded ? new FileInfo(ApkPath).Length : 0;
            if (summary.result == BuildResult.Succeeded && !succeeded)
                details.AppendLine("빌드 보고서는 성공을 반환했으나 APK 파일이 없습니다.");
            WriteSummary(succeeded ? "Succeeded" : "Failed (" + summary.result + ")", bytes,
                succeeded ? summary.totalErrors : Math.Max(1, summary.totalErrors), details.ToString());
        }

        static void UpgradeMain()
        {
            var main = SceneManager.GetSceneByPath(MainScene);
            bool opened = !main.isLoaded;
            if (opened) main = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Additive);
            try
            {
                if (main.isDirty)
                    throw new InvalidOperationException("Main 씬의 편집 내용을 저장한 뒤 다시 빌드하세요.");
                foreach (var root in main.GetRootGameObjects())
                {
                    var game = root.GetComponentInChildren<PaintGame>(true);
                    if (!game) continue;
                    if (SceneUpgrader.AddMissing(game))
                    {
                        EditorSceneManager.MarkSceneDirty(main);
                        if (!EditorSceneManager.SaveScene(main))
                            throw new IOException("Main 씬 업그레이드를 저장하지 못했습니다.");
                    }
                    return;
                }
                throw new InvalidOperationException("Main 씬에서 PaintGame을 찾지 못했습니다.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(main, true);
            }
        }

        static void WriteSummary(string result, long bytes, int errors, string details)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText(LogPath, $"Result: {result}\nAPK: {ApkPath}\nSize: {bytes} bytes\nErrors: {errors}\n{details}");
            if (errors == 0) Debug.Log($"[PaintWorkshop] {ApkPath} ({bytes} bytes)");
            else Debug.LogError($"[PaintWorkshop] APK build {result}. See {LogPath}");
        }
    }
}