#if ENABLE_VR || UNITY_GAMECORE
using System.Collections;
using NUnit.Framework;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace UnityEngine.XR.Interaction.Toolkit.Tests
{
    [TestFixture]
    class XRInteractionSimulatorTests : InputTestFixture
    {
        // This scene is empty.
        const string k_EmptyScenePath = "Packages/com.unity.xr.interaction.toolkit/Tests/Scenes/XRInteractionSimulatorTests.EmptyScene.unity";

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            TestUtilities.DisableAllInputSystemActions();
            Assume.That(SceneManager.sceneCount, Is.EqualTo(1));

            // InputTestFixture resets the Input System, so register the simulated device layouts again.
            // This matches the registration in SimulatedInputLayoutLoader.
            InputSystem.InputSystem.RegisterLayout<XRSimulatedHMD>(
                matches: new InputDeviceMatcher()
                    .WithProduct(nameof(XRSimulatedHMD)));
            InputSystem.InputSystem.RegisterLayout<XRSimulatedController>(
                matches: new InputDeviceMatcher()
                    .WithProduct(nameof(XRSimulatedController)));
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            // Unload the test scene if it was loaded additively, even when the test failed before reaching its end,
            // so later tests start with a single loaded scene. After a Single load it is the only scene and stays loaded.
            var scene = SceneManager.GetSceneByPath(k_EmptyScenePath);
            if (scene.isLoaded && SceneManager.sceneCount > 1)
                yield return SceneManager.UnloadSceneAsync(scene);
        }

        [TearDown]
        public override void TearDown()
        {
            TestUtilities.DestroyAllSceneObjects();
            base.TearDown();
        }

        [UnityTest]
        [Description("Loading a scene resets the simulated device poses only when the load destroys the XR Origin, so the camera starts at the new XR Origin. A persistent XR Origin keeps the poses.")]
        [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
        public IEnumerator SceneLoadResetsDevicePosesWhenXROriginIsDestroyed([Values] bool xrOriginPersists, [Values(LoadSceneMode.Single, LoadSceneMode.Additive)] LoadSceneMode mode)
        {
#if UNITY_EDITOR
            var xrOrigin = TestUtilities.CreateXROrigin();

            // The simulator finds the camera with Camera.main, the same as for an XR Origin set up in a scene.
            xrOrigin.Camera.tag = "MainCamera";

            // The simulator applies the Camera Y Offset to the simulated device poses when XR Simulation is the active
            // loader, so set it to zero to keep the expected poses independent of the project's XR settings.
            xrOrigin.CameraYOffset = 0f;
            if (xrOriginPersists)
                Object.DontDestroyOnLoad(xrOrigin.gameObject);

            // The simulator persists across scene loads, the same as when XRInteractionSimulatorLoader creates it.
            var simulator = new GameObject("XR Interaction Simulator").AddComponent<XRInteractionSimulator>();
            Object.DontDestroyOnLoad(simulator.gameObject);
            var headset = InputSystem.InputSystem.GetDevice<XRSimulatedHMD>();
            var leftController = InputSystem.InputSystem.GetDevice<XRSimulatedController>(InputSystem.CommonUsages.LeftHand);
            var rightController = InputSystem.InputSystem.GetDevice<XRSimulatedController>(InputSystem.CommonUsages.RightHand);

            // Move forward, the same as pressing the forward key. The simulator ignores movement input during the
            // first second of Play mode.
            yield return new WaitUntil(() => Time.time > 1f);
            simulator.translateZInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            simulator.translateZInput.manualValue = 1f;
            yield return null;

            simulator.translateZInput.manualValue = 0f;
            yield return null;

            var comparer = Vector3ComparerWithEqualsOperator.Instance;
            var headsetPositionBeforeLoad = headset.centerEyePosition.ReadValue();
            var leftControllerPositionBeforeLoad = leftController.devicePosition.ReadValue();
            var rightControllerPositionBeforeLoad = rightController.devicePosition.ReadValue();
            Assume.That(headsetPositionBeforeLoad, Is.Not.EqualTo(Vector3.zero).Using(comparer));
            Assume.That(leftControllerPositionBeforeLoad, Is.Not.EqualTo(XRSimulatorUtility.leftDeviceDefaultInitialPosition).Using(comparer));
            Assume.That(rightControllerPositionBeforeLoad, Is.Not.EqualTo(XRSimulatorUtility.rightDeviceDefaultInitialPosition).Using(comparer));

            var sceneLoad = EditorSceneManager.LoadSceneAsyncInPlayMode(k_EmptyScenePath, new LoadSceneParameters(mode));
            yield return sceneLoad;

            // Let the simulator apply its poses to the simulated devices after the load.
            yield return null;

            var scene = SceneManager.GetSceneByPath(k_EmptyScenePath);
            Assume.That(scene.isLoaded, Is.True);

            // Only a Single load destroys an XR Origin that is not persistent.
            var expectReset = !xrOriginPersists && mode == LoadSceneMode.Single;
            Assume.That(xrOrigin == null, Is.EqualTo(expectReset));

            if (expectReset)
                AssertDevicePositions(Vector3.zero, XRSimulatorUtility.leftDeviceDefaultInitialPosition, XRSimulatorUtility.rightDeviceDefaultInitialPosition);
            else
                AssertDevicePositions(headsetPositionBeforeLoad, leftControllerPositionBeforeLoad, rightControllerPositionBeforeLoad);
#else
            yield return null;
#endif
        }

        [UnityTest]
        [Description("Loading a scene keeps the simulated device poses when there is no XR Origin.")]
        [UnityPlatform(RuntimePlatform.WindowsEditor, RuntimePlatform.OSXEditor, RuntimePlatform.LinuxEditor)]
        public IEnumerator SceneLoadKeepsDevicePosesWithoutXROrigin()
        {
#if UNITY_EDITOR
            // A camera without an XR Origin, which the simulator finds with Camera.main.
            new GameObject("Camera").AddComponent<Camera>().tag = "MainCamera";

            var simulator = new GameObject("XR Interaction Simulator").AddComponent<XRInteractionSimulator>();
            Object.DontDestroyOnLoad(simulator.gameObject);
            var headset = InputSystem.InputSystem.GetDevice<XRSimulatedHMD>();

            // Move forward, the same as pressing the forward key. The simulator ignores movement input during the
            // first second of Play mode.
            yield return new WaitUntil(() => Time.time > 1f);
            simulator.translateZInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            simulator.translateZInput.manualValue = 1f;
            yield return null;

            simulator.translateZInput.manualValue = 0f;
            yield return null;

            var comparer = Vector3ComparerWithEqualsOperator.Instance;
            var headsetPositionBeforeLoad = headset.centerEyePosition.ReadValue();
            Assume.That(headsetPositionBeforeLoad, Is.Not.EqualTo(Vector3.zero).Using(comparer));

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(k_EmptyScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            Assert.That(headset.centerEyePosition.ReadValue(), Is.EqualTo(headsetPositionBeforeLoad).Using(comparer));
#else
            yield return null;
#endif
        }

        [UnityTest]
        [Description("Destroying the XR Origin outside of a scene load, for example to respawn it, resets the simulated device poses.")]
        public IEnumerator RespawningXROriginResetsDevicePoses()
        {
            var xrOrigin = TestUtilities.CreateXROrigin();
            xrOrigin.Camera.tag = "MainCamera";
            xrOrigin.CameraYOffset = 0f;

            var simulator = new GameObject("XR Interaction Simulator").AddComponent<XRInteractionSimulator>();
            var headset = InputSystem.InputSystem.GetDevice<XRSimulatedHMD>();

            // Move forward, the same as pressing the forward key. The simulator ignores movement input during the
            // first second of Play mode.
            yield return new WaitUntil(() => Time.time > 1f);
            simulator.translateZInput.inputSourceMode = XRInputValueReader.InputSourceMode.ManualValue;
            simulator.translateZInput.manualValue = 1f;
            yield return null;

            simulator.translateZInput.manualValue = 0f;
            yield return null;

            Assume.That(headset.centerEyePosition.ReadValue(), Is.Not.EqualTo(Vector3.zero).Using(Vector3ComparerWithEqualsOperator.Instance));

            // Respawn the XR Origin. The old one is destroyed at the end of this frame.
            Object.Destroy(xrOrigin.gameObject);
            var respawnedXROrigin = TestUtilities.CreateXROrigin();
            respawnedXROrigin.Camera.tag = "MainCamera";
            respawnedXROrigin.CameraYOffset = 0f;

            yield return null;

            Assume.That(xrOrigin == null, Is.True);
            AssertDevicePositions(Vector3.zero, XRSimulatorUtility.leftDeviceDefaultInitialPosition, XRSimulatorUtility.rightDeviceDefaultInitialPosition);
        }

        static void AssertDevicePositions(Vector3 headsetPosition, Vector3 leftControllerPosition, Vector3 rightControllerPosition)
        {
            var comparer = Vector3ComparerWithEqualsOperator.Instance;
            Assert.That(InputSystem.InputSystem.GetDevice<XRSimulatedHMD>().centerEyePosition.ReadValue(), Is.EqualTo(headsetPosition).Using(comparer));
            Assert.That(InputSystem.InputSystem.GetDevice<XRSimulatedController>(InputSystem.CommonUsages.LeftHand).devicePosition.ReadValue(), Is.EqualTo(leftControllerPosition).Using(comparer));
            Assert.That(InputSystem.InputSystem.GetDevice<XRSimulatedController>(InputSystem.CommonUsages.RightHand).devicePosition.ReadValue(), Is.EqualTo(rightControllerPosition).Using(comparer));
        }
    }
}
#endif
