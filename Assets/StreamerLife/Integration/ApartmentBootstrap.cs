using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    /// <summary>
    /// Single composition root. The room, devices, career, UI and movement keep their own logic.
    /// No hidden network, save data or fallback render pipeline.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ApartmentBootstrap : MonoBehaviour
    {
        public ApartmentLayout Layout { get; private set; }
        public WorkstationRig Workstation { get; private set; }
        public ApartmentGameFlow GameFlow { get; private set; }
        public string StartupError { get; private set; }

        private GameObject worldRoot;
        private bool attempted;
        // Test assemblies are friends, this is never serialized or exposed to the player.
        internal string IsolatedSaveDirectory { get; set; }

        private void Awake()
        {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (!BrandStorageProbe.BeforeWorld(out string brandPhase)) return;
            if (!PortableCareerProbe.BeforeWorld(out string portableProbePhase)) return;
            if (!ApartmentPlayerProbe.BeforeWorld(this, out string playerProbeDirectory)) return;
            if (!ApartmentPlayerEvidence.BeforeWorld(this)) return;
            bool initialized = TryInitialize();
            if (playerProbeDirectory != null)
            {
                if (initialized) ApartmentPlayerProbe.Attach(this, playerProbeDirectory);
                else ApartmentPlayerProbe.FailStartup(playerProbeDirectory, StartupError);
            }
            if(portableProbePhase!=null)
            {
                if(initialized)PortableCareerProbe.Attach(this,portableProbePhase);
                else PortableCareerProbe.FailStartup(StartupError);
            }
            if(brandPhase!=null)
            {
                if(initialized)BrandStorageProbe.Attach(this,brandPhase);
                else BrandStorageProbe.Fail(StartupError);
            }
#else
            TryInitialize();
#endif
        }

        public bool TryInitialize()
        {
            if (GameFlow != null) return true;
            if (attempted) return false;
            attempted = true;

            try
            {
                if (!(GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset))
                    throw new InvalidOperationException("Не настроен HDRP. В Unity выполните Tools → Streamer Life True → Configure HDRP project.");
                if (GetComponentsInChildren<ApartmentGameFlow>(true).Length != 0)
                    throw new InvalidOperationException("В стартовой сцене уже есть контроллер игры.");

                worldRoot = new GameObject("Квартира • Streamer Life");
                worldRoot.transform.SetParent(transform, false);

                Layout = ApartmentFactory.Build(worldRoot.transform);
                ValidateLayout(Layout);

                Workstation = WorkstationRig.Create(Layout.Desk);
                ValidateWorkstation(Workstation);
                if (ApartmentAudio.Instance != null)
                    throw new InvalidOperationException("В сцене уже существует звук другой квартиры.");
                var audio = ApartmentAudio.Create(Workstation.Pc, Layout.Window,
                    persistPreferences: string.IsNullOrEmpty(IsolatedSaveDirectory));
                audio.transform.SetParent(worldRoot.transform, true);

                var desktopObject = new GameObject("Компьютер • Тихая волна");
                desktopObject.transform.SetParent(worldRoot.transform, false);
                var desktop = desktopObject.AddComponent<ComputerDesktop>();

                GameFlow = ApartmentGameFlow.Build(
                    worldRoot.transform, Layout.Spawn, Layout.DeliverySpot, null,
                    Workstation, audio, desktop,
                    evening => Layout.Lighting.SetEvening(evening),
                    null, IsolatedSaveDirectory,
                    setWallPaint: value => Layout.SetWallPaint(value),
                    setFloorFinish: value => Layout.SetFloorFinish(value),
                    setCeilingPaint: value => Layout.SetCeilingPaint(value),
                    setCurtainFinish: value => Layout.SetCurtainFinish(value),
                    refreshReflections: () => Layout.RefreshReflections());
                GameFlow.ConfigureHomes(new ApartmentHomes(worldRoot.transform, Layout, Workstation, next => Layout=next));

                ConfigureCamera(GameFlow.Player.Eyes);
                Physics.SyncTransforms();

                ValidateCameras(GameFlow.Player.Eyes);
                Debug.Log("STL_BOOTSTRAP_READY: real apartment, workstation, camera and game flow initialized.");
                return true;
            }
            catch (Exception ex)
            {
                StartupError = ex.Message;
                Debug.LogException(ex, this);
                if (worldRoot != null)
                {
                    worldRoot.SetActive(false);
                    Destroy(worldRoot);
                }
                GameFlow = null;
                Layout = null;
                Workstation = null;
                return false;
            }
        }

        private void ValidateCameras(Camera main)
        {
            int listeners = worldRoot.GetComponentsInChildren<AudioListener>(true).Length;
            if (listeners != 1 || !main.CompareTag("MainCamera") || main.targetTexture != null)
                throw new InvalidOperationException("В квартире нужна ровно одна основная игровая камера и один AudioListener.");
            foreach (var other in worldRoot.GetComponentsInChildren<Camera>(true))
            {
                if (other == main) continue;
                // The in-game FPS deliberately owns a second off-screen render target, not a second view.
                if (other.CompareTag("MainCamera") || (other.enabled && other.targetTexture == null))
                    throw new InvalidOperationException("Дополнительная камера не изолирована в текстуру мини-игры.");
            }
        }

        private static void ConfigureCamera(Camera camera)
        {
            if (camera == null)
                throw new InvalidOperationException("Ход игры не создал игровую камеру.");

            camera.allowHDR = true;
            // Layer 30 contains only the fictional FPS rendered into a monitor texture.
            camera.cullingMask &= ~(1 << 30);
            var hdrp = camera.GetComponent<HDAdditionalCameraData>();
            if (hdrp == null) hdrp = camera.gameObject.AddComponent<HDAdditionalCameraData>();
            hdrp.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            hdrp.SMAAQuality = HDAdditionalCameraData.SMAAQualityLevel.High;
            hdrp.stopNaNs = true;
            hdrp.dithering = true;
        }

        private static void ValidateLayout(ApartmentLayout layout)
        {
            if (layout == null || layout.Root == null || layout.Spawn == null || layout.Desk == null ||
                layout.Window == null || layout.DeliverySpot == null ||
                layout.Lighting == null)
                throw new InvalidOperationException("Не хватает обязательной точки квартиры или контроллера света.");
        }

        private static void ValidateWorkstation(WorkstationRig rig)
        {
            if (rig == null || rig.Pc == null || rig.SeatEye == null || rig.ScreenCenter == null ||
                rig.MicrophoneMount == null || rig.StandExit == null || rig.OldMicrophone == null ||
                rig.NewMicrophone == null || rig.DeskSurface == null || rig.Chair == null || rig.Monitor == null)
                throw new InvalidOperationException("Не удалось собрать необходимую компьютерную технику и кресло.");
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(StartupError)) return;
            // Deliberately only an error path, never a placeholder for gameplay.
            var style = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.Box(new Rect(Screen.width * .1f, Screen.height * .25f,
                Screen.width * .8f, Screen.height * .42f),
                "Streamer Life\n\nНе удалось запустить квартиру.\n" + StartupError +
                "\n\nПроверьте Console / Player.log.", style);
        }
    }
}
