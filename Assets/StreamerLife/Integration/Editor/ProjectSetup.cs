using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    /// <summary>One-time authoring setup; never silently replaces an existing authored pipeline asset.</summary>
    internal static class ProjectSetup
    {
        private const string SettingsPath = "Assets/StreamerLife/Settings";
        private const string PipelinePath = SettingsPath + "/ApartmentHDRP.asset";

        [InitializeOnLoadMethod]
        private static void ScheduleFreshCheckoutSetup()
        {
            // A fresh editor session can author the proper HDRP asset. Never mutate another
            // authored pipeline or repeatedly run settings changes during Play/import.
            if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            EditorApplication.delayCall += ConfigureFreshProject;
        }

        private static void ConfigureFreshProject()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ConfigureFreshProject;
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || GraphicsSettings.defaultRenderPipeline != null)
                return;
            const string attempt = "StreamerLifeTrue.HDRPSetupAttempted";
            if (SessionState.GetBool(attempt, false)) return;
            SessionState.SetBool(attempt, true);
            try { Configure(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        [MenuItem("Tools/Streamer Life True/Configure HDRP project")]
        public static void Configure()
        {
            if (!AssetDatabase.IsValidFolder(SettingsPath))
                AssetDatabase.CreateFolder("Assets/StreamerLife", "Settings");

            // HDRP 17.7 invokes its global-settings creation and migration from the asset's OnEnable.
            var pipeline = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(PipelinePath) != null)
                    throw new InvalidOperationException("The selected HDRP asset path is occupied.");

                pipeline = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                var features = pipeline.currentPlatformRenderPipelineSettings;
                features.supportRayTracing = false;
                features.supportSSR = true;
                features.supportSSGI = true;
                features.supportSSAO = true;
                features.supportVolumetrics = true;
                pipeline.currentPlatformRenderPipelineSettings = features;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int currentQuality = QualitySettings.GetQualityLevel();
            try
            {
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
            }
            finally
            {
                QualitySettings.SetQualityLevel(currentQuality, false);
            }

            PlayerSettings.productName = "Streamer Life";
            PlayerSettings.companyName = "Streamer Life";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.streamerlifetrue.game");
            // BuildWindows sets the exact requested release/development version. Do not reset it during routine configuration.
            if(string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion))PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.forceSingleInstance = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,
                new[] { GraphicsDeviceType.Direct3D11 });
            ConfigureLegacyInput();
            ProjectBrandIcon.Configure();
            AssetDatabase.SaveAssets();
            Debug.Log("Streamer Life True: HDRP project configured. Review the HDRP Wizard and render the start scene before accepting.");
        }

        private static void ConfigureLegacyInput()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (settings.Length == 0)
                throw new InvalidOperationException("Unity PlayerSettings were not initialized.");
            var serialized = new SerializedObject(settings[0]);
            var handler = serialized.FindProperty("activeInputHandler");
            if (handler == null)
            {
                Debug.LogWarning("Check the Player Settings Active Input Handling: use Input Manager (Old) for this project.");
                return;
            }

            // Old Input Manager is built in and supplies the legacy pointer/keyboard EventSystem.
            if (handler.intValue == 1)
            {
                handler.intValue = 0;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Debug.LogWarning("Active Input Handling changed to Input Manager (Old); restart the Editor if prompted.");
            }
        }
    }
}
