using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    public static class PlayerBuild
    {
        public const string StartupScene = "Assets/StreamerLife/Scenes/Apartment.unity";
        private const string DefaultOutput = "Builds/Windows/StreamerLifeTrue.exe";

        [MenuItem("Tools/Streamer Life True/Open startup scene")]
        public static void OpenStartupScene()
        {
            ProjectSetup.Configure();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureStartupScene();
            EditorSceneManager.OpenScene(StartupScene);
        }

        // Deterministic entry point for one-time fresh-checkout configuration.
        public static void PrepareProject()
        {
            ProjectSetup.Configure();
            EnsureStartupScene();
            AssetDatabase.SaveAssets();
        }

        private static void EnsureStartupScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StartupScene) == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/StreamerLife/Scenes"))
                    AssetDatabase.CreateFolder("Assets/StreamerLife", "Scenes");
                var newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    var bootstrap = new GameObject("Streamer Life True");
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(bootstrap, newScene);
                    bootstrap.AddComponent<ApartmentBootstrap>();
                    if (!EditorSceneManager.SaveScene(newScene, StartupScene))
                        throw new BuildFailedException("Не удалось сохранить стартовую сцену.");
                }
                finally
                {
                    EditorSceneManager.CloseScene(newScene, true);
                }
            }

            // Preserve any additional authored scene entries; the startup scene always goes first.
            var remaining = EditorBuildSettings.scenes.Where(s => s.path != StartupScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(StartupScene, true) }
                .Concat(remaining).ToArray();
        }

        [MenuItem("Tools/Streamer Life True/Build Windows x64")]
        public static void BuildWindows()
        {
            try
            {
                var target = BuildTarget.StandaloneWindows64;
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                    throw new BuildFailedException("Установите Windows Build Support (Mono) для Unity 6000.7.1f1.");
                if (EditorUserBuildSettings.activeBuildTarget != target)
                    throw new BuildFailedException("Сначала выберите Windows x64 в Build Profiles (или -buildTarget StandaloneWindows64).");

                PrepareProject();
                if (EditorApplication.isCompiling)
                    throw new BuildFailedException("Настройки изменили компиляцию. Дождитесь импорта и повторите сборку.");
                if (!(GraphicsSettings.defaultRenderPipeline is HDRenderPipelineAsset))
                    throw new BuildFailedException("HDRP не назначен. Сборка остановлена.");

                StreamerLifeTrue.EditorAssets.WorkstationNativeGate.Validate();
                ThirdPartyNoticeWriter.Validate();
                var version = ReadArgument("-streamerVersion") ?? PlayerSettings.bundleVersion;
                if (version.Length > 40 || !Regex.IsMatch(version, @"\A(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-[0-9A-Za-z.-]+)?\z"))
                    throw new BuildFailedException("Invalid candidate version.");
                PlayerSettings.bundleVersion = version;
                bool development = Environment.GetCommandLineArgs().Contains("-streamerDevelopment");
                var options = BuildOptions.StrictMode | BuildOptions.DetailedBuildReport;
                if (development) options |= BuildOptions.Development;
                var output = ReadArgument("-streamerOutputPath") ?? DefaultOutput;
                // The CLI parameter is an explicit path chosen by the local builder.
                if (!Path.IsPathRooted(output))
                    output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, output);
                output = Path.GetFullPath(output);
                if (!string.Equals(Path.GetFileName(output), "StreamerLifeTrue.exe", StringComparison.OrdinalIgnoreCase))
                    throw new BuildFailedException("Windows Player должен сохранять стабильное имя StreamerLifeTrue.exe.");
                WindowsGameIdentityContract.ValidateConfigured(PlayerSettings.companyName,PlayerSettings.productName,
                    PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone));
                Debug.Log($"STL_PLAYER_IDENTITY_READY: company={PlayerSettings.companyName}; product={PlayerSettings.productName}; version={PlayerSettings.bundleVersion}; executable={Path.GetFileName(output)}; identifier={PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone)}");
                Directory.CreateDirectory(Path.GetDirectoryName(output));

                // The installed launcher 1.1.2 validates the documented loose player data.
                // CompressWithLz4 would put globalgamemanagers inside data.unity3d; the ZIP already compresses our files.
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = output,
                    target = target,
                    options = options,
                });

                if (report.summary.result != BuildResult.Succeeded || !File.Exists(output))
                    throw new BuildFailedException("Windows x64 не собрана: " + report.summary.result);
                WindowsGameIdentityContract.ValidateConfigured(PlayerSettings.companyName,PlayerSettings.productName,
                    PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone));
                WindowsGameIdentityContract.WriteForActualBuild(output,version,development);
                ThirdPartyNoticeWriter.Write(Path.GetDirectoryName(output));
                Debug.Log($"Windows x64 {(development ? "Development" : "Release")} build {version}: {output}, {report.summary.totalSize} bytes. Windows run and HDRP visuals still require real validation.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        private static string ReadArgument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
