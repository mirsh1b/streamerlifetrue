using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.TestTools;

namespace StreamerLifeTrue.Tests
{
    public sealed class ApartmentCompositionTests
    {
        private GameObject instance;
        private string directory;
        private ApartmentBootstrap apartment;
        private int oldFrameTarget, oldVsync;
        private bool oldAudioPause, oldCursorVisible, captured;
        private CursorLockMode oldCursorLock;

        [UnitySetUp]
        public IEnumerator CreateIsolatedApartment()
        {
            oldFrameTarget = Application.targetFrameRate;
            oldVsync = QualitySettings.vSyncCount;
            oldAudioPause = AudioListener.pause;
            oldCursorLock = Cursor.lockState;
            oldCursorVisible = Cursor.visible;
            captured = true;
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.TypeOf<HDRenderPipelineAsset>(),
                "Run ProjectSetup.Configure in a legitimate Unity 6000.7.1f1 Editor before PlayMode tests.");
            Assert.That(UnityEngine.Object.FindAnyObjectByType<ApartmentBootstrap>(), Is.Null,
                "The isolated test expects an empty test scene, not an already running career.");

            directory = Path.Combine(Path.GetTempPath(), "streamer-playmode-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            instance = new GameObject("Isolated apartment check");
            instance.SetActive(false);
            apartment = instance.AddComponent<ApartmentBootstrap>();
            apartment.IsolatedSaveDirectory = directory;
            instance.SetActive(true);
            yield return null;
            Assert.That(apartment.StartupError, Is.Null.Or.Empty, apartment.StartupError);
            Assert.That(apartment.GameFlow, Is.Not.Null);
            Assert.That(apartment.GameFlow.Career.HasSave, Is.False);
        }

        [UnityTearDown]
        public IEnumerator CleanupOnlyTestObjects()
        {
            if (instance != null) UnityEngine.Object.Destroy(instance);
            yield return null;
            if (captured)
            {
                Application.targetFrameRate = oldFrameTarget;
                QualitySettings.vSyncCount = oldVsync;
                AudioListener.pause = oldAudioPause;
                Cursor.lockState = oldCursorLock;
                Cursor.visible = oldCursorVisible;
            }
            if (directory != null && Directory.Exists(directory)) Directory.Delete(directory, true);
        }

        [UnityTest]
        public IEnumerator ActualCompositionHasUsableScaleAndCorrectMicSwitch()
        {
            var player = apartment.GameFlow.Player;
            var rig = apartment.Workstation;
            Assert.That(player.Eyes.GetComponent<HDAdditionalCameraData>(), Is.Not.Null);
            Assert.That(player.Eyes.CompareTag("MainCamera"), Is.True);
            Assert.That(instance.GetComponentsInChildren<AudioListener>(true).Length, Is.EqualTo(1));
            Assert.That(ApartmentAudio.Instance, Is.Not.Null);
            Assert.That(ApartmentAudio.Instance.transform.IsChildOf(instance.transform), Is.True);

            Physics.SyncTransforms();
            Assert.That(ApartmentWalker.TryFreeFloor(apartment.Layout.Spawn.position, out _),
                Is.True, "Entrance must have free player capsule placement.");
            Assert.That(ApartmentWalker.TryFreeFloor(rig.StandExit.position, out _),
                Is.True, "Chair needs a usable departure point.");
            Assert.That(Vector3.Distance(rig.SeatEye.position, rig.ScreenCenter.position),
                Is.InRange(.55f, 1.35f), "Plausible desk/monitor viewing distance.");
            Assert.That(rig.OldMicrophone.gameObject.activeSelf, Is.True);
            Assert.That(rig.NewMicrophone.gameObject.activeSelf, Is.False);
            rig.SetMicrophoneInstalled(true);
            Assert.That(rig.OldMicrophone.gameObject.activeSelf, Is.False);
            Assert.That(rig.NewMicrophone.gameObject.activeSelf, Is.True);

            Assert.That(apartment.GameFlow.Career.StartNewCareer(false), Is.True);
            Assert.That(File.Exists(Path.Combine(directory, "career.json")), Is.True,
                "The real career path must be the isolated temporary test directory.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FocusedActualInteractionBlocksWallsThenSeatsAndStands()
        {
            if (!Application.isFocused)
                Assert.Ignore("Interactive ray/seat test requires the actual focused Game View.");

            var flow = apartment.GameFlow;
            var rig = apartment.Workstation;
            flow.StartCareer(false);
            Assert.That(flow.Mode, Is.EqualTo(ApartmentMode.Walking));
            Assert.That(flow.IsPaused, Is.False);
            yield return null; // StartCareer debounces interaction until the next frame.

            // The real keyboard is a collider registered by GameFlow. Face it from a safe floor.
            Assert.That(ApartmentWalker.TryFreeFloor(rig.StandExit.position, out var safe), Is.True);
            Vector3 target = rig.Keyboard.position + Vector3.up * .02f;
            Aim(flow.Player, safe, target);
            Vector3 eye = flow.Player.Eyes.transform.position;
            var rayBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rayBlocker.transform.SetParent(instance.transform, true);
            rayBlocker.transform.position = Vector3.Lerp(eye, target, .5f);
            rayBlocker.transform.localScale = Vector3.one * .25f;
            Physics.SyncTransforms();
            Assert.That(Physics.Raycast(eye, (target - eye).normalized, out var blockedHit, 1.8f,
                ApartmentWalker.SolidMask, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(blockedHit.collider, Is.EqualTo(rayBlocker.GetComponent<Collider>()));
            Assert.That(WorldActionTarget.Aim(flow.Player.Eyes), Is.Null);
            Assert.That(flow.TryUseFocusedObject(), Is.False,
                "A solid intervening object must block the real interaction ray.");
            UnityEngine.Object.Destroy(rayBlocker);
            yield return null;

            Aim(flow.Player, safe, target);
            Assert.That(flow.TryUseFocusedObject(), Is.True, "Use a real workstation collider, not teleport.");
            Assert.That(flow.TryUseFocusedObject(), Is.False, "Interaction must not run twice in one frame.");
            yield return WaitForMode(flow, ApartmentMode.Computer);
            Assert.That(Vector3.Distance(flow.Player.Eyes.transform.position, rig.SeatEye.position),
                Is.LessThan(.075f));
            Assert.That(flow.ComputerView, Is.EqualTo(ComputerViewMode.Physical));
            Vector3 seatedEye = flow.Player.Eyes.transform.position;
            Assert.That(flow.RequestComputerView(ComputerViewMode.Focus), Is.True);
            yield return null;
            Assert.That(flow.ComputerView, Is.EqualTo(ComputerViewMode.Focus));
            Assert.That(Vector3.Distance(flow.Player.Eyes.transform.position, seatedEye), Is.LessThan(.002f));
            Assert.That(flow.RequestComputerView(ComputerViewMode.Focus), Is.False);
            Assert.That(flow.RequestComputerView(ComputerViewMode.Physical), Is.True);
            yield return null;
            Assert.That(flow.ComputerView, Is.EqualTo(ComputerViewMode.Physical));
            Assert.That(Vector3.Distance(flow.Player.Eyes.transform.position, seatedEye), Is.LessThan(.002f));
            Assert.That(flow.RequestStandAtComputer(), Is.True, "A validated exit must exist.");
            yield return WaitForMode(flow, ApartmentMode.Walking);
            Assert.That(ApartmentWalker.TryFreeFloor(flow.Player.transform.position, out _),
                Is.True, "Standing returns to a free floor position.");
        }

        private static void Aim(ApartmentWalker player, Vector3 feet, Vector3 target)
        {
            var dir = Vector3.ProjectOnPlane(target - feet, Vector3.up);
            float yaw = Quaternion.LookRotation(dir, Vector3.up).eulerAngles.y;
            player.Place(feet, yaw);
            player.Eyes.transform.rotation = Quaternion.LookRotation(
                target - player.Eyes.transform.position, Vector3.up);
            Physics.SyncTransforms();
        }

        private static IEnumerator WaitForMode(ApartmentGameFlow flow, ApartmentMode mode)
        {
            float deadline = Time.realtimeSinceStartup + 4f;
            while (flow.Mode != mode && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(flow.Mode, Is.EqualTo(mode), "Transition timeout.");
        }
    }
}
