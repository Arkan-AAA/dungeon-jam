using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Jam.EditorTools
{
    /// <summary>
    /// Одна кнопка для сборки билда под Windows.
    /// Меню: Jam → Build Windows. Из консоли: -executeMethod Jam.EditorTools.BuildScript.BuildWindowsCli
    /// </summary>
    public static class BuildScript
    {
        private const string OutputDir = "Builds/Win64";
        private const string ExecutableName = "DungeonJam.exe";

        [MenuItem("Jam/Build Windows")]
        public static void BuildWindowsMenu()
        {
            BuildWindows(false);
        }

        /// <summary>Точка входа для batchmode: Unity -quit -batchmode -executeMethod ...</summary>
        public static void BuildWindowsCli()
        {
            BuildWindows(true);
        }

        private static void BuildWindows(bool batchMode)
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[Build] В Build Settings нет включённых сцен — собирать нечего.");
                Fail(batchMode);
                return;
            }

            var projectRoot = Path.GetDirectoryName(Application.dataPath);
            var outputDir = Path.Combine(projectRoot, OutputDir);
            var executablePath = Path.Combine(outputDir, ExecutableName);

            if (Directory.Exists(outputDir))
            {
                Directory.Delete(outputDir, true);
            }

            Directory.CreateDirectory(outputDir);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = executablePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };

            Debug.Log($"[Build] {ProductName()} {PlayerSettings.bundleVersion} → {executablePath} ({scenes.Length} сцен)");

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                // Unity помечает папку с Burst-отладкой как «не отгружать» — чистим её сразу.
                foreach (var leftover in Directory.GetDirectories(outputDir, "*_DoNotShip"))
                {
                    Directory.Delete(leftover, true);
                }

                Debug.Log($"[Build] Готово: {OutputDir}/{ExecutableName}, {summary.totalSize / (1024f * 1024f):0.0} МБ, {summary.totalTime.TotalSeconds:0} с");
            }
            else
            {
                Debug.LogError($"[Build] Провал: {summary.result}, ошибок: {summary.totalErrors}");
                Fail(batchMode);
            }
        }

        private static string ProductName()
        {
            return string.IsNullOrEmpty(PlayerSettings.productName) ? "DungeonJam" : PlayerSettings.productName;
        }

        private static void Fail(bool batchMode)
        {
            if (batchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
