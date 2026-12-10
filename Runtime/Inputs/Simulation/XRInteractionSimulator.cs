#if AR_FOUNDATION_5_2_OR_NEWER && (UNITY_EDITOR || UNITY_STANDALONE_OSX || UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX)
#define XR_SIMULATION_AVAILABLE
#endif

using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine.Assertions;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.XR;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.Hands;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Utilities;
#if UNITY_6000_5_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

#if XR_HANDS_1_1_OR_NEWER
using UnityEngine.XR.Hands;

#endif

#if XR_SIMULATION_AVAILABLE
using UnityEngine.XR.Simulation;
#endif

namespace UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation
{
    /// <summary>
    /// A component which handles mouse and keyboard input from the user and uses it to
    /// simulate on-device interaction in XR Interaction Toolkit.
    /// </summary>
    /// <remarks>
    /// This class does not directly manipulate the camera or controllers which are part of
    /// the XR Origin, but rather drives them indirectly through simulated input devices.
    /// <br /><br />
    /// Use the Package Manager window to install the <i>XR Interaction Simulator</i> sample into
    /// your project to get sample mouse and keyboard bindings for Input System actions that
    /// this component expects. The sample also includes a prefab of a <see cref="GameObject"/>
    /// with this component attached that has references to those sample actions already set.
    /// To make use of this simulator, add the prefab to your scene (the prefab makes use
    /// of <see cref="InputActionManager"/> to ensure the Input System actions are enabled).
    /// <br /><br />
    /// Note that the XR Origin must read the position and rotation of the HMD and controllers
    /// by using Input System actions (such as by using <see cref="ActionBasedController"/>
    /// and <see cref="TrackedPoseDriver"/>) for this simulator to work as expected.
    /// Attempting to use XR input subsystem device methods (such as by using <see cref="XRController"/>
    /// and <see cref="SpatialTracking.TrackedPoseDriver"/>) will not work as expected
    /// since this simulator depends on the Input System to drive the simulated devices.
    /// </remarks>
#if UNITY_6000_5_OR_NEWER
    [NoAutoStaticsCleanup]
#endif
    [AddComponentMenu("XR/Debug/XR Interaction Simulator", 11)]
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_InteractionSimulator)]
    [HelpURL(XRHelpURLConstants.k_XRInteractionSimulator)]
    public class XRInteractionSimulator : MonoBehaviour
    {
        enum HitType
        {
            None,
            Object,
            WorldUI,
            ScreenUI,
        }

        /// <summary>
        /// Additional multiplier of the normalized scroll input.
        /// </summary>
        /// <remarks>
        /// The serialized mouse scroll sensitivity values were originally created when the input system always reported
        /// the values in a platform specific input range, which on Windows typically meant each notch of the wheel would
        /// report a multiple of 120. Now that the <see cref="m_MouseScrollValue"/> is stored normalized,
        /// this multiplier causes the original intended effective sensitivity to be kept.
        /// </remarks>
        /// <seealso cref="mouseScrollRotateSensitivity"/>
        const float k_MouseScrollSensitivity = ScrollUtility.windowsPlatformSpecificDivisor;

        const float k_DeviceLeftRightOffsetAmount = 0.1f;
        const float k_DeviceForwardOffsetAmount = 0.3f;
        const float k_DeviceDownOffsetAmount = 0.045f;
        const float k_DefaultRaycastDistance = 10f;
        const int k_MaxRaycastHits = 16;

        [SerializeField]
        [Tooltip("The Transform that contains the Camera. This is usually the \"Head\" of XR Origins. Automatically set to the first enabled camera tagged MainCamera if unset.")]
        Transform m_CameraTransform;

        /// <summary>
        /// The <see cref="Transform"/> that contains the <see cref="Camera"/>. This is usually the "Head" of XR Origins.
        /// Automatically set to <see cref="Camera.main"/> if unset.
        /// </summary>
        public Transform cameraTransform
        {
            get => m_CameraTransform;
            set => m_CameraTransform = value;
        }

        [SerializeField]
        [Tooltip("The Transform that contains the left controller. Automatically set to the Left Controller reference in the XR Input Modality Manager if unset.")]
        Transform m_LeftControllerTransform;

        /// <summary>
        /// The <see cref="Transform"/> that contains the left controller.
        /// Automatically set to the reference to the left controller in the <see cref="XRInputModalityManager"/> if unset.
        /// If it is unset and there is no modality manager then it will be set to the <see cref="cameraTransform"/>.
        /// </summary>
        public Transform leftControllerTransform
        {
            get => m_LeftControllerTransform;
            set => m_LeftControllerTransform = value;
        }

        [SerializeField]
        [Tooltip("The Transform that contains the right controller. Automatically set to the Right Controller reference in the XR Input Modality Manager if unset.")]
        Transform m_RightControllerTransform;

        /// <summary>
        /// The <see cref="Transform"/> that contains the right controller.
        /// Automatically set to the reference to the right controller in the <see cref="XRInputModalityManager"/> if unset.
        /// If it is unset and there is no modality manager then it will be set to the <see cref="cameraTransform"/>.
        /// </summary>
        public Transform rightControllerTransform
        {
            get => m_RightControllerTransform;
            set => m_RightControllerTransform = value;
        }

        [SerializeField]
        [Tooltip("The Transform used for left hand aiming. Automatically set to the best fit Aim Pose for the left controller or hand, using the Left Hand Game Object reference from the XR Input Modality Manager if unset.")]
        Transform m_LeftHandAimTransform;

        /// <summary>
        /// The <see cref="Transform"/> used for left hand aiming.
        /// Automatically set to the best fit Aim Pose for the left controller or hand, using the Left Hand Game Object
        /// reference from the <see cref="XRInputModalityManager"/> if unset.
        /// If it is unset and there is no modality manager then it will be set to the <see cref="cameraTransform"/>.
        /// </summary>
        public Transform leftHandAimTransform
        {
            get => m_LeftHandAimTransform;
            set => m_LeftHandAimTransform = value;
        }

        [SerializeField]
        [Tooltip("The Transform used for right hand aiming. Automatically set to the best fit Aim Pose for the right controller or hand, using the Right Hand Game Object reference from the XR Input Modality Manager if unset.")]
        Transform m_RightHandAimTransform;

        /// <summary>
        /// The <see cref="Transform"/> used for right hand aiming.
        /// Automatically set to the best fit Aim Pose for the right controller or hand, using the Right Hand Game Object
        /// reference from the <see cref="XRInputModalityManager"/> if unset.
        /// If it is unset and there is no modality manager then it will be set to the <see cref="cameraTransform"/>.
        /// </summary>
        public Transform rightHandAimTransform
        {
            get => m_RightHandAimTransform;
            set => m_RightHandAimTransform = value;
        }

        [SerializeField]
        [Tooltip("The corresponding manager for this simulator that handles the lifecycle of the simulated devices.")]
        SimulatedDeviceLifecycleManager m_DeviceLifecycleManager;

        /// <summary>
        /// The corresponding manager for this simulator that handles the lifecycle of the simulated devices.
        /// </summary>
        /// <remarks>
        /// If this value is not set, the simulator will either find a lifecycle manager in the scene or create one.
        /// </remarks>
        public SimulatedDeviceLifecycleManager deviceLifecycleManager
        {
            get => m_DeviceLifecycleManager;
            set => m_DeviceLifecycleManager = value;
        }

        /// <summary>
        /// The corresponding manager for this simulator that handles the hand expressions.
        /// </summary>
        /// <remarks>
        /// If this value is not set, the simulator will find a hand expression manager in the scene.
        /// </remarks>
        [Obsolete("SimulatedHandExpressionManager has been marked for deprecation and will be replaced with SimulatedHandPlaybackManager in future versions.", true)]
        public SimulatedHandExpressionManager handExpressionManager
        {
            get => default;
            set => _ = value;
        }

        [SerializeField]
        [Tooltip("The corresponding manager for this simulator that handles the simulated hand playback.")]
        SimulatedHandPlaybackManager m_HandPlaybackManager;

        /// <summary>
        /// The corresponding manager for this simulator that handles the simulated hand playback.
        /// </summary>
        /// <remarks>
        /// If this value is not set, the simulator will either find a hand playback manager in the scene or create one.
        /// </remarks>
        public SimulatedHandPlaybackManager handPlaybackManager
        {
            get => m_HandPlaybackManager;
            set => m_HandPlaybackManager = value;
        }

        [SerializeField]
        [Tooltip("The optional Interaction Simulator UI prefab to use along with the XR Interaction Simulator.")]
        GameObject m_InteractionSimulatorUI;

        /// <summary>
        /// The optional Interaction Simulator UI prefab to use along with the XR Interaction Simulator.
        /// </summary>
        public GameObject interactionSimulatorUI
        {
            get => m_InteractionSimulatorUI;
            set => m_InteractionSimulatorUI = value;
        }

        [SerializeField]
        [Tooltip("Whether the HMD should report the pose as fully tracked or unavailable/inferred.")]
        bool m_HMDIsTracked = true;

        /// <summary>
        /// Whether the HMD should report the pose as fully tracked or unavailable/inferred.
        /// </summary>
        public bool hmdIsTracked
        {
            get => m_HMDIsTracked;
            set => m_HMDIsTracked = value;
        }

        [SerializeField]
        [Tooltip("Which tracking values the HMD should report as being valid or meaningful to use, which could mean either tracked or inferred.")]
        InputTrackingState m_HMDTrackingState = InputTrackingState.Position | InputTrackingState.Rotation;

        /// <summary>
        /// Which tracking values the HMD should report as being valid or meaningful to use, which could mean either tracked or inferred.
        /// </summary>
        public InputTrackingState hmdTrackingState
        {
            get => m_HMDTrackingState;
            set => m_HMDTrackingState = value;
        }

        [SerializeField]
        [Tooltip("Whether the left-hand controller should report the pose as fully tracked or unavailable/inferred.")]
        bool m_LeftControllerIsTracked = true;

        /// <summary>
        /// Whether the left-hand controller should report the pose as fully tracked or unavailable/inferred.
        /// </summary>
        public bool leftControllerIsTracked
        {
            get => m_LeftControllerIsTracked;
            set => m_LeftControllerIsTracked = value;
        }

        [SerializeField]
        [Tooltip("Which tracking values the left-hand controller should report as being valid or meaningful to use, which could mean either tracked or inferred.")]
        InputTrackingState m_LeftControllerTrackingState = InputTrackingState.Position | InputTrackingState.Rotation;

        /// <summary>
        /// Which tracking values the left-hand controller should report as being valid or meaningful to use, which could mean either tracked or inferred.
        /// </summary>
        public InputTrackingState leftControllerTrackingState
        {
            get => m_LeftControllerTrackingState;
            set => m_LeftControllerTrackingState = value;
        }

        [SerializeField]
        [Tooltip("Whether the right-hand controller should report the pose as fully tracked or unavailable/inferred.")]
        bool m_RightControllerIsTracked = true;

        /// <summary>
        /// Whether the right-hand controller should report the pose as fully tracked or unavailable/inferred.
        /// </summary>
        public bool rightControllerIsTracked
        {
            get => m_RightControllerIsTracked;
            set => m_RightControllerIsTracked = value;
        }

        [SerializeField]
        [Tooltip("Which tracking values the right-hand controller should report as being valid or meaningful to use, which could mean either tracked or inferred.")]
        InputTrackingState m_RightControllerTrackingState = InputTrackingState.Position | InputTrackingState.Rotation;

        /// <summary>
        /// Which tracking values the right-hand controller should report as being valid or meaningful to use, which could mean either tracked or inferred.
        /// </summary>
        public InputTrackingState rightControllerTrackingState
        {
            get => m_RightControllerTrackingState;
            set => m_RightControllerTrackingState = value;
        }

        [SerializeField]
        [Tooltip("Whether the left hand should report the pose as fully tracked or unavailable/inferred.")]
        bool m_LeftHandIsTracked = true;

        /// <summary>
        /// Whether the left hand should report the pose as fully tracked or unavailable/inferred.
        /// </summary>
        public bool leftHandIsTracked
        {
            get => m_LeftHandIsTracked;
            set => m_LeftHandIsTracked = value;
        }

        [SerializeField]
        [Tooltip("Whether the right hand should report the pose as fully tracked or unavailable/inferred.")]
        bool m_RightHandIsTracked = true;

        /// <summary>
        /// Whether the right hand should report the pose as fully tracked or unavailable/inferred.
        /// </summary>
        public bool rightHandIsTracked
        {
            get => m_RightHandIsTracked;
            set => m_RightHandIsTracked = value;
        }

        [SerializeField]
        [Tooltip("The input used to translate in the x-axis (left/right) while held.")]
        XRInputValueReader<float> m_TranslateXInput = new XRInputValueReader<float>("Translate X");

        /// <summary>
        /// The input used to translate in the x-axis (left/right) while held.
        /// </summary>
        public XRInputValueReader<float> translateXInput
        {
            get => m_TranslateXInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_TranslateXInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to translate in the y-axis (up/down) while held.")]
        XRInputValueReader<float> m_TranslateYInput = new XRInputValueReader<float>("Translate Y");

        /// <summary>
        /// The input used to translate in the y-axis (up/down) while held.
        /// </summary>
        public XRInputValueReader<float> translateYInput
        {
            get => m_TranslateYInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_TranslateYInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to translate in the z-axis (forward/back) while held.")]
        XRInputValueReader<float> m_TranslateZInput = new XRInputValueReader<float>("Translate Z");

        /// <summary>
        /// The input used to translate in the z-axis (forward/back) while held.
        /// </summary>
        public XRInputValueReader<float> translateZInput
        {
            get => m_TranslateZInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_TranslateZInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to toggle enable manipulation of the left-hand controller when pressed.")]
        XRInputButtonReader m_ToggleManipulateLeftInput = new XRInputButtonReader("Toggle Manipulate Left");

        /// <summary>
        /// The input used to toggle enable manipulation of the left-hand controller when pressed.
        /// </summary>
        /// <seealso cref="toggleManipulateRightInput"/>
        public XRInputButtonReader toggleManipulateLeftInput
        {
            get => m_ToggleManipulateLeftInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_ToggleManipulateLeftInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to toggle enable manipulation of the right-hand controller when pressed")]
        XRInputButtonReader m_ToggleManipulateRightInput = new XRInputButtonReader("Toggle Manipulate Right");

        /// <summary>
        /// The input used to toggle enable manipulation of the right-hand controller when pressed.
        /// </summary>
        /// <seealso cref="toggleManipulateLeftInput"/>
        public XRInputButtonReader toggleManipulateRightInput
        {
            get => m_ToggleManipulateRightInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_ToggleManipulateRightInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used for controlling the left-hand device's actions for buttons or hand expressions.")]
        XRInputButtonReader m_LeftDeviceActionsInput = new XRInputButtonReader("Left Device Actions");

        /// <summary>
        /// The input used for controlling the left-hand device's actions for buttons or hand expressions.
        /// </summary>
        public XRInputButtonReader leftDeviceActionsInput
        {
            get => m_LeftDeviceActionsInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_LeftDeviceActionsInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to cycle between the different available devices.")]
        XRInputButtonReader m_CycleDevicesInput = new XRInputButtonReader("Cycle Devices");

        /// <summary>
        /// The input used to cycle between the different available devices.
        /// </summary>
        public XRInputButtonReader cycleDevicesInput
        {
            get => m_CycleDevicesInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_CycleDevicesInput, value, this);
        }

        [SerializeField]
        [Tooltip("The keyboard input used to rotate by a scaled amount along or about the x- and y-axes.")]
        XRInputValueReader<Vector2> m_KeyboardRotationDeltaInput = new XRInputValueReader<Vector2>("Keyboard Rotation Delta");

        /// <summary>
        /// The keyboard input used to rotate by a scaled amount along or about the x- and y-axes.
        /// </summary>
        public XRInputValueReader<Vector2> keyboardRotationDeltaInput
        {
            get => m_KeyboardRotationDeltaInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_KeyboardRotationDeltaInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to toggle associated inputs from a mouse device.")]
        XRInputButtonReader m_ToggleMouseInput = new XRInputButtonReader("Toggle Mouse");

        /// <summary>
        /// The input used to toggle associated inputs from a mouse device.
        /// </summary>
        /// <seealso cref="mouseRotationDeltaInput"/>
        /// <seealso cref="mouseScrollInput"/>
        public XRInputButtonReader toggleMouseInput
        {
            get => m_ToggleMouseInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_ToggleMouseInput, value, this);
        }

        [SerializeField]
        [Tooltip("The mouse input used to rotate by a scaled amount along or about the x- and y-axes.")]
        XRInputValueReader<Vector2> m_MouseRotationDeltaInput = new XRInputValueReader<Vector2>("Mouse Rotation Delta");

        /// <summary>
        /// The mouse input used to rotate by a scaled amount along or about the x- and y-axes.
        /// </summary>
        /// <remarks>
        /// Typically bound to the screen-space motion delta of the mouse in pixels.
        /// </remarks>
        /// <seealso cref="keyboardRotationDeltaInput"/>
        public XRInputValueReader<Vector2> mouseRotationDeltaInput
        {
            get => m_MouseRotationDeltaInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_MouseRotationDeltaInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to translate or rotate by a scaled amount along or about the z-axis.")]
        XRInputValueReader<Vector2> m_MouseScrollInput = new XRInputValueReader<Vector2>("Mouse Scroll");

        /// <summary>
        /// The input used to translate or rotate by a scaled amount along or about the z-axis.
        /// </summary>
        /// <remarks>
        /// Typically bound to the horizontal and vertical scroll wheels, though only the vertical is used.
        /// </remarks>
        public XRInputValueReader<Vector2> mouseScrollInput
        {
            get => m_MouseScrollInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_MouseScrollInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the Grip control of the manipulated controller device(s).")]
        XRInputButtonReader m_GripInput = new XRInputButtonReader("Grip");

        /// <summary>
        /// The input used to control the Grip control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader gripInput
        {
            get => m_GripInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_GripInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the Trigger control of the manipulated controller device(s).")]
        XRInputButtonReader m_TriggerInput = new XRInputButtonReader("Trigger");

        /// <summary>
        /// The input used to control the Trigger control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader triggerInput
        {
            get => m_TriggerInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_TriggerInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the PrimaryButton control of the manipulated controller device(s).")]
        XRInputButtonReader m_PrimaryButtonInput = new XRInputButtonReader("Primary Button");

        /// <summary>
        /// The input used to control the PrimaryButton control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader primaryButtonInput
        {
            get => m_PrimaryButtonInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_PrimaryButtonInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the SecondaryButton control of the manipulated controller device(s).")]
        XRInputButtonReader m_SecondaryButtonInput = new XRInputButtonReader("Secondary Button");

        /// <summary>
        /// The input used to control the SecondaryButton control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader secondaryButtonInput
        {
            get => m_SecondaryButtonInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_SecondaryButtonInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the Menu control of the manipulated controller device(s).")]
        XRInputButtonReader m_MenuInput = new XRInputButtonReader("Menu");

        /// <summary>
        /// The input used to control the Menu control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader menuInput
        {
            get => m_MenuInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_MenuInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the Primary2DAxisClick control of the manipulated controller device(s).")]
        XRInputButtonReader m_Primary2DAxisClickInput = new XRInputButtonReader("Primary 2D Axis Click");

        /// <summary>
        /// The input used to control the Primary2DAxisClick control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader primary2DAxisClickInput
        {
            get => m_Primary2DAxisClickInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_Primary2DAxisClickInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the Secondary2DAxisClick control of the manipulated controller device(s).")]
        XRInputButtonReader m_Secondary2DAxisClickInput = new XRInputButtonReader("Secondary 2D Axis Click");

        /// <summary>
        /// The input used to control the Secondary2DAxisClick control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader secondary2DAxisClickInput
        {
            get => m_Secondary2DAxisClickInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_Secondary2DAxisClickInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the Primary2DAxisTouch control of the manipulated controller device(s).")]
        XRInputButtonReader m_Primary2DAxisTouchInput = new XRInputButtonReader("Primary 2D Axis Touch");

        /// <summary>
        /// The input used to control the Primary2DAxisTouch control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader primary2DAxisTouchInput
        {
            get => m_Primary2DAxisTouchInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_Primary2DAxisTouchInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the Secondary2DAxisTouch control of the manipulated controller device(s).")]
        XRInputButtonReader m_Secondary2DAxisTouchInput = new XRInputButtonReader("Secondary 2D Axis Touch");

        /// <summary>
        /// The input used to control the Secondary2DAxisTouch control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader secondary2DAxisTouchInput
        {
            get => m_Secondary2DAxisTouchInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_Secondary2DAxisTouchInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the PrimaryTouch control of the manipulated controller device(s).")]
        XRInputButtonReader m_PrimaryTouchInput = new XRInputButtonReader("Primary Touch");

        /// <summary>
        /// The input used to control the PrimaryTouch control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader primaryTouchInput
        {
            get => m_PrimaryTouchInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_PrimaryTouchInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the SecondaryTouch control of the manipulated controller device(s).")]
        XRInputButtonReader m_SecondaryTouchInput = new XRInputButtonReader("Secondary Touch");

        /// <summary>
        /// The input used to control the SecondaryTouch control of the manipulated controller device(s).
        /// </summary>
        public XRInputButtonReader secondaryTouchInput
        {
            get => m_SecondaryTouchInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_SecondaryTouchInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to constrain the translation or rotation to the x-axis when moving the mouse or resetting. May be combined with another axis constraint to constrain to a plane.")]
        XRInputButtonReader m_XConstraintInput = new XRInputButtonReader("X Constraint");

        /// <summary>
        /// The input used to constrain the translation or rotation to the x-axis when moving the mouse or resetting.
        /// May be combined with another axis constraint to constrain to a plane.
        /// </summary>
        /// <seealso cref="yConstraintInput"/>
        /// <seealso cref="zConstraintInput"/>
        public XRInputButtonReader xConstraintInput
        {
            get => m_XConstraintInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_XConstraintInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to constrain the translation or rotation to the y-axis when moving the mouse or resetting. May be combined with another axis constraint to constrain to a plane.")]
        XRInputButtonReader m_YConstraintInput = new XRInputButtonReader("Y Constraint");

        /// <summary>
        /// The input used to constrain the translation or rotation to the y-axis when moving the mouse or resetting.
        /// May be combined with another axis constraint to constrain to a plane.
        /// </summary>
        /// <seealso cref="xConstraintInput"/>
        /// <seealso cref="zConstraintInput"/>
        public XRInputButtonReader yConstraintInput
        {
            get => m_YConstraintInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_YConstraintInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to constrain the translation or rotation to the z-axis when moving the mouse or resetting. May be combined with another axis constraint to constrain to a plane.")]
        XRInputButtonReader m_ZConstraintInput = new XRInputButtonReader("Z Constraint");

        /// <summary>
        /// The input used to constrain the translation or rotation to the z-axis when moving the mouse or resetting.
        /// May be combined with another axis constraint to constrain to a plane.
        /// </summary>
        /// <seealso cref="xConstraintInput"/>
        /// <seealso cref="yConstraintInput"/>
        public XRInputButtonReader zConstraintInput
        {
            get => m_ZConstraintInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_ZConstraintInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to cause the manipulated device(s) to reset position or rotation (depending on the effective manipulation mode).")]
        XRInputButtonReader m_ResetInput = new XRInputButtonReader("Reset");

        /// <summary>
        /// The input used to cause the manipulated device(s) to reset position or rotation
        /// </summary>
        /// <remarks>
        /// Resets position to <see cref="Vector3.zero"/> and rotation to <see cref="Quaternion.identity"/>.
        /// May be combined with axis constraints (<see cref="xConstraintInput"/>, <see cref="yConstraintInput"/>, and <see cref="zConstraintInput"/>).
        /// </remarks>
        public XRInputButtonReader resetInput
        {
            get => m_ResetInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_ResetInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to control the value of one or more 2D Axis controls on the manipulated controller device(s).")]
        XRInputValueReader<Vector2> m_Axis2DInput = new XRInputValueReader<Vector2>("Axis 2D");

        /// <summary>
        /// The input used to control the value of one or more 2D Axis controls on the manipulated controller device(s).
        /// </summary>
        /// <remarks>
        /// Typically bound to IJKL on a keyboard, and controls the primary and/or secondary 2D Axis controls on them.
        /// </remarks>
        public XRInputValueReader<Vector2> axis2DInput
        {
            get => m_Axis2DInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_Axis2DInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to toggle enable manipulation of the Primary2DAxis of the controllers when pressed.")]
        XRInputButtonReader m_TogglePrimary2DAxisTargetInput = new XRInputButtonReader("Toggle Primary 2D Axis Target");

        /// <summary>
        /// The input used to toggle enable manipulation of the <see cref="Axis2DTargets.Primary2DAxis"/> of the controllers when pressed.
        /// </summary>
        /// <seealso cref="toggleSecondary2DAxisTargetInput"/>
        /// <seealso cref="axis2DInput"/>
        public XRInputButtonReader togglePrimary2DAxisTargetInput
        {
            get => m_TogglePrimary2DAxisTargetInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_TogglePrimary2DAxisTargetInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to toggle enable manipulation of the Secondary2DAxis of the controllers when pressed.")]
        XRInputButtonReader m_ToggleSecondary2DAxisTargetInput = new XRInputButtonReader("Toggle Secondary 2D Axis Target");

        /// <summary>
        /// The input used to toggle enable manipulation of the <see cref="Axis2DTargets.Secondary2DAxis"/> of the controllers when pressed.
        /// </summary>
        /// <seealso cref="togglePrimary2DAxisTargetInput"/>
        public XRInputButtonReader toggleSecondary2DAxisTargetInput
        {
            get => m_ToggleSecondary2DAxisTargetInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_ToggleSecondary2DAxisTargetInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to cycle the quick-action for controller inputs or hand expressions.")]
        XRInputButtonReader m_CycleQuickActionInput = new XRInputButtonReader("Cycle Quick Action");

        /// <summary>
        /// The input used to cycle the quick-action for controller inputs or hand expressions.
        /// </summary>
        /// <seealso cref="togglePerformQuickActionInput"/>
        public XRInputButtonReader cycleQuickActionInput
        {
            get => m_CycleQuickActionInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_CycleQuickActionInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to perform the currently active quick-action controller input or hand expression.")]
        XRInputButtonReader m_TogglePerformQuickActionInput = new XRInputButtonReader("Toggle Perform Quick Action");

        /// <summary>
        /// The input used to perform the currently active quick-action controller input or hand expression.
        /// </summary>
        /// <seealso cref="cycleQuickActionInput"/>
        public XRInputButtonReader togglePerformQuickActionInput
        {
            get => m_TogglePerformQuickActionInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_TogglePerformQuickActionInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to toggle manipulation of only the head pose.")]
        XRInputButtonReader m_ToggleManipulateHeadInput = new XRInputButtonReader("Toggle Manipulate Head");

        /// <summary>
        /// The input used to toggle manipulation of only the head pose.
        /// </summary>
        public XRInputButtonReader toggleManipulateHeadInput
        {
            get => m_ToggleManipulateHeadInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_ToggleManipulateHeadInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input used to toggle point-and-click select. This input is interpreted as a trigger press when over UI objects, and otherwise a grip press.")]
        XRInputButtonReader m_MouseClickInput = new XRInputButtonReader("Mouse Click");

        /// <summary>
        /// The input used to toggle point-and-click select.
        /// </summary>
        /// <remarks>
        /// This input is interpreted as a trigger press when over UI objects, otherwise it is
        /// interpreted as a grip press.
        /// </remarks>
        public XRInputButtonReader mouseClickInput
        {
            get => m_MouseClickInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_MouseClickInput, value, this);
        }

        [SerializeField]
        [Tooltip("The input that represents the current screen-space position of the mouse in pixels.")]
        XRInputValueReader<Vector2> m_MousePointInput = new XRInputValueReader<Vector2>("Mouse Point");

        /// <summary>
        /// The input that represents the current screen-space position of the mouse in pixels.
        /// </summary>
        public XRInputValueReader<Vector2> mousePointInput
        {
            get => m_MousePointInput;
            set => XRInputReaderUtility.SetInputProperty(ref m_MousePointInput, value, this);
        }

        [SerializeField, Range(0f, 1f)]
        [Tooltip("The amount of the simulated grip on the controller when the Grip control is pressed.")]
        float m_GripAmount = 1f;

        /// <summary>
        /// The amount of the simulated grip on the controller when the Grip control is pressed.
        /// </summary>
        /// <seealso cref="gripInput"/>
        public float gripAmount
        {
            get => m_GripAmount;
            set => m_GripAmount = value;
        }

        [SerializeField, Range(0f, 1f)]
        [Tooltip("The amount of the simulated trigger pull on the controller when the Trigger control is pressed.")]
        float m_TriggerAmount = 1f;

        /// <summary>
        /// The amount of the simulated trigger pull on the controller when the Trigger control is pressed.
        /// </summary>
        /// <seealso cref="triggerInput"/>
        public float triggerAmount
        {
            get => m_TriggerAmount;
            set => m_TriggerAmount = value;
        }

        [SerializeField]
        [Tooltip("Speed of translation in the x-axis (left/right) when triggered by input.")]
        float m_TranslateXSpeed = 0.2f;

        /// <summary>
        /// Speed of translation in the x-axis (left/right) when triggered by input.
        /// </summary>
        /// <seealso cref="translateXInput"/>
        /// <seealso cref="translateYSpeed"/>
        /// <seealso cref="translateZSpeed"/>
        public float translateXSpeed
        {
            get => m_TranslateXSpeed;
            set => m_TranslateXSpeed = value;
        }

        [SerializeField]
        [Tooltip("Speed of translation in the y-axis (up/down) when triggered by input.")]
        float m_TranslateYSpeed = 0.2f;

        /// <summary>
        /// Speed of translation in the y-axis (up/down) when triggered by input.
        /// </summary>
        /// <seealso cref="translateYInput"/>
        /// <seealso cref="translateXSpeed"/>
        /// <seealso cref="translateZSpeed"/>
        public float translateYSpeed
        {
            get => m_TranslateYSpeed;
            set => m_TranslateYSpeed = value;
        }

        [SerializeField]
        [Tooltip("Speed of translation in the z-axis (forward/back) when triggered by input.")]
        float m_TranslateZSpeed = 0.2f;

        /// <summary>
        /// Speed of translation in the z-axis (forward/back) when triggered by input.
        /// </summary>
        /// <seealso cref="translateZInput"/>
        /// <seealso cref="translateXSpeed"/>
        /// <seealso cref="translateYSpeed"/>
        public float translateZSpeed
        {
            get => m_TranslateZSpeed;
            set => m_TranslateZSpeed = value;
        }

        [SerializeField]
        [Tooltip("Speed multiplier applied for body translation when triggered by input.")]
        float m_BodyTranslateMultiplier = 5f;

        /// <summary>
        /// Speed multiplier applied for body translation when triggered by input.
        /// </summary>
        /// <seealso cref="translateXSpeed"/>
        /// <seealso cref="translateYSpeed"/>
        /// <seealso cref="translateZSpeed"/>
        public float bodyTranslateMultiplier
        {
            get => m_BodyTranslateMultiplier;
            set => m_BodyTranslateMultiplier = value;
        }

        [SerializeField]
        [Tooltip("Sensitivity of rotation along the x-axis (pitch) when triggered by input.")]
        float m_RotateXSensitivity = 0.2f;

        /// <summary>
        /// Sensitivity of rotation along the x-axis (pitch) when triggered by input.
        /// </summary>
        /// <seealso cref="mouseRotationDeltaInput"/>
        /// <seealso cref="keyboardRotationDeltaInput"/>
        /// <seealso cref="rotateYSensitivity"/>
        /// <seealso cref="mouseScrollRotateSensitivity"/>
        public float rotateXSensitivity
        {
            get => m_RotateXSensitivity;
            set => m_RotateXSensitivity = value;
        }

        [SerializeField]
        [Tooltip("Sensitivity of rotation along the y-axis (yaw) when triggered by input.")]
        float m_RotateYSensitivity = 0.2f;

        /// <summary>
        /// Sensitivity of rotation along the y-axis (yaw) when triggered by input.
        /// </summary>
        /// <seealso cref="mouseRotationDeltaInput"/>
        /// <seealso cref="keyboardRotationDeltaInput"/>
        /// <seealso cref="rotateXSensitivity"/>
        /// <seealso cref="mouseScrollRotateSensitivity"/>
        public float rotateYSensitivity
        {
            get => m_RotateYSensitivity;
            set => m_RotateYSensitivity = value;
        }

        [SerializeField]
        [Tooltip("Sensitivity of rotation along the z-axis (roll) when triggered by mouse scroll input.")]
        float m_MouseScrollRotateSensitivity = 0.05f;

        /// <summary>
        /// Sensitivity of rotation along the z-axis (roll) when triggered by mouse scroll input.
        /// </summary>
        /// <seealso cref="mouseScrollInput"/>
        /// <seealso cref="rotateXSensitivity"/>
        /// <seealso cref="rotateYSensitivity"/>
        public float mouseScrollRotateSensitivity
        {
            get => m_MouseScrollRotateSensitivity;
            set => m_MouseScrollRotateSensitivity = value;
        }

        [SerializeField]
        [Tooltip("A boolean value of whether to invert the y-axis when rotating." +
            "\nA false value (default) means typical FPS style where moving up/down pitches up/down." +
            "\nA true value means flight control style where moving up/down pitches down/up.")]
        bool m_RotateYInvert;

        /// <summary>
        /// A boolean value of whether to invert the y-axis of mouse input when rotating.
        /// A <see langword="false"/> value (default) means typical FPS style where moving up/down pitches up/down.
        /// A <see langword="true"/> value means flight control style where moving up/down pitches down/up.
        /// </summary>
        public bool rotateYInvert
        {
            get => m_RotateYInvert;
            set => m_RotateYInvert = value;
        }

        [SerializeField]
        [Tooltip("The coordinate space in which translation should operate.")]
        Space m_TranslateSpace = Space.Screen;

        /// <summary>
        /// The coordinate space in which translation should operate.
        /// </summary>
        public Space translateSpace
        {
            get => m_TranslateSpace;
            set => m_TranslateSpace = value;
        }

        [SerializeField]
        [Tooltip("The subset of quick-action controller buttons/inputs that a user can shift through in the simulator.")]
        List<ControllerInputMode> m_QuickActionControllerInputModes = new List<ControllerInputMode>();

        /// <summary>
        /// The subset of quick-action controller buttons/inputs that a user can shift through in the simulator.
        /// </summary>
        /// <seealso cref="cycleQuickActionInput"/>
        /// <seealso cref="togglePerformQuickActionInput"/>
        public List<ControllerInputMode> quickActionControllerInputModes
        {
            get => m_QuickActionControllerInputModes;
            set => m_QuickActionControllerInputModes = value;
        }

        [SerializeField]
        [Tooltip("Enables point-and-click mode which is active by default, otherwise falls back to mouse input for controller rotation.")]
        bool m_UsePointAndClick = true;

        /// <summary>
        /// Enables point-and-click mode which is active by default, otherwise falls back to mouse input for controller rotation.
        /// </summary>
        public bool usePointAndClick
        {
            get => m_UsePointAndClick;
            set => m_UsePointAndClick = value;
        }

        [SerializeField, Range(0f, 1f)]
        [Tooltip("The radius around the camera, in meters, used when filtering point-and-click raycast hits so a simulated device does not aim at geometry too close to the camera.")]
        float m_DeviceAimCameraRadius = 0.5f;

        /// <summary>
        /// The radius around the camera, in meters, used when filtering point-and-click raycast hits so a
        /// simulated device does not aim at geometry too close to the camera.
        /// </summary>
        public float deviceAimCameraRadius
        {
            get => m_DeviceAimCameraRadius;
            set => m_DeviceAimCameraRadius = value;
        }

#if XR_HANDS_1_1_OR_NEWER
        [SerializeField]
        [Tooltip("The default handedness when starting the simulator and using point-and-click in FPS mode. Note: Changing this property at runtime will not change the currently active handedness.")]
        Handedness m_DefaultPointAndClickHandedness = Handedness.Right;

        /// <summary>
        /// The default handedness when starting the simulator and using point-and-click in FPS mode.
        /// Note: Changing this property at runtime will not change the currently active handedness.
        /// </summary>
        public Handedness defaultPointAndClickHandedness
        {
            get => m_DefaultPointAndClickHandedness;
            set => m_DefaultPointAndClickHandedness = value;
        }
#endif

        [SerializeField]
        [Tooltip("The simulated hand expression that will be used to trigger point-and-click select.")]
        SimulatedHandExpression m_PointAndClickHandExpression;

        /// <summary>
        /// The simulated hand expression that will be used to trigger point-and-click select.
        /// </summary>
        public SimulatedHandExpression pointAndClickHandExpression
        {
            get => m_PointAndClickHandExpression;
            set => m_PointAndClickHandExpression = value;
        }

        /// <summary>
        /// The currently active/targeted devices in the interaction simulator.
        /// </summary>
        /// <remarks>
        /// Values set through this property are buffered and applied at the start of the next frame.
        /// </remarks>
        [Obsolete("targetedDeviceInput has been deprecated in XRI 3.6.0. Use currentState.targetedDeviceInput instead.", true)]
        public TargetedDevices targetedDeviceInput
        {
            get => default;
            set => _ = value;
        }

        /// <summary>
        /// The controller input mode which the controller should currently simulate.
        /// </summary>
        [Obsolete("controllerInputMode has been deprecated in XRI 3.6.0. Use currentState.currentControllerInputMode instead.", true)]
        public ControllerInputMode controllerInputMode => default;

        /// <summary>
        /// The left controller input mode which the controller should currently simulate.
        /// </summary>
        [Obsolete("leftControllerInputMode has been deprecated in XRI 3.6.0. Use currentState.leftControllerInputMode instead.", true)]
        public ControllerInputMode leftControllerInputMode => default;

        /// <summary>
        /// The right controller input mode which the controller should currently simulate.
        /// </summary>
        [Obsolete("rightControllerInputMode has been deprecated in XRI 3.6.0. Use currentState.rightControllerInputMode instead.", true)]
        public ControllerInputMode rightControllerInputMode => default;

        /// <summary>
        /// The hand expression which the simulated hands should currently simulate.
        /// </summary>
        [Obsolete("currentHandExpression has been deprecated in XRI 3.6.0. Use currentState.currentHandExpression instead.", true)]
        public SimulatedHandExpression currentHandExpression => default;

        /// <summary>
        /// The left hand expression which the simulated hands should currently simulate.
        /// </summary>
        [Obsolete("leftCurrentHandExpression has been deprecated in XRI 3.6.0. Use currentState.leftHandExpression instead.", true)]
        public SimulatedHandExpression leftCurrentHandExpression => default;

        /// <summary>
        /// The right hand expression which the simulated hands should currently simulate.
        /// </summary>
        [Obsolete("rightCurrentHandExpression has been deprecated in XRI 3.6.0. Use currentState.rightHandExpression instead.", true)]
        public SimulatedHandExpression rightCurrentHandExpression => default;

        bool m_PointAndClickActive;

        /// <summary>
        /// Whether or not point-and-click mode is currently active in the simulator.
        /// </summary>
        /// <remarks>
        /// This property only refers to whether or not the currently manipulated device supports point-and-click.
        /// For a way to turn off the point-and-click feature completely, set <see cref="usePointAndClick"/> to false.
        /// </remarks>
        public bool pointAndClickActive => m_PointAndClickActive;

        readonly XRInteractionSimulatorState m_CurrentState = new XRInteractionSimulatorState();

        /// <summary>
        /// The current simulator state.
        /// </summary>
        public XRInteractionSimulatorState currentState => m_CurrentState;

        readonly XRInteractionSimulatorState m_PreviousState = new XRInteractionSimulatorState();

        /// <summary>
        /// The simulator state for the previous frame.
        /// </summary>
        public XRInteractionSimulatorState previousState => m_PreviousState;

        /// <summary>
        /// One or more 2D Axis controls that keyboard input should apply to (or none).
        /// </summary>
        /// <remarks>
        /// Used to control a combination of the position (<see cref="Axis2DTargets.Position"/>),
        /// primary 2D axis (<see cref="Axis2DTargets.Primary2DAxis"/>), or
        /// secondary 2D axis (<see cref="Axis2DTargets.Secondary2DAxis"/>) of manipulated device(s).
        /// </remarks>
        /// <seealso cref="translateXInput"/>
        /// <seealso cref="translateYInput"/>
        /// <seealso cref="translateZInput"/>
        /// <seealso cref="axis2DInput"/>
        public Axis2DTargets axis2DTargets { get; set; } = Axis2DTargets.Primary2DAxis;

        /// <summary>
        /// Whether the simulator is manipulating the Left device (controller or hand).
        /// </summary>
        [Obsolete("manipulatingLeftDevice has been deprecated in XRI 3.6.0. Use currentState.manipulatingLeftDevice instead.", true)]
        public bool manipulatingLeftDevice => default;

        /// <summary>
        /// Whether the simulator is manipulating the Right device (controller or hand).
        /// </summary>
        [Obsolete("manipulatingRightDevice has been deprecated in XRI 3.6.0. Use currentState.manipulatingRightDevice instead.", true)]
        public bool manipulatingRightDevice => default;

        /// <summary>
        /// Whether the simulator is manipulating the Left Controller.
        /// </summary>
        [Obsolete("manipulatingLeftController has been deprecated in XRI 3.6.0. Use currentState.manipulatingLeftController instead.", true)]
        public bool manipulatingLeftController => default;

        /// <summary>
        /// Whether the simulator is manipulating the Right Controller.
        /// </summary>
        [Obsolete("manipulatingRightController has been deprecated in XRI 3.6.0. Use currentState.manipulatingRightController instead.", true)]
        public bool manipulatingRightController => default;

        /// <summary>
        /// Whether the simulator is manipulating the Left Hand.
        /// </summary>
        [Obsolete("manipulatingLeftHand has been deprecated in XRI 3.6.0. Use currentState.manipulatingLeftHand instead.", true)]
        public bool manipulatingLeftHand => default;

        /// <summary>
        /// Whether the simulator is manipulating the Right Hand.
        /// </summary>
        [Obsolete("manipulatingRightHand has been deprecated in XRI 3.6.0. Use currentState.manipulatingRightHand instead.", true)]
        public bool manipulatingRightHand => default;

        /// <summary>
        /// Whether the simulator is manipulating the HMD.
        /// </summary>
        [Obsolete("manipulatingHMD has been deprecated in XRI 3.6.0. Use currentState.manipulatingHMD instead.", true)]
        public bool manipulatingHMD => default;

        /// <summary>
        /// Whether the simulator is manipulating the HMD, Left Controller, and Right Controller as if the whole player was turning their torso,
        /// similar to a typical FPS style.
        /// </summary>
        [Obsolete("manipulatingFPS has been deprecated in XRI 3.6.0. Use currentState.manipulatingFPS instead.", true)]
        public bool manipulatingFPS => default;

        /// <summary>
        /// The runtime instance of the XR Interaction Simulator.
        /// </summary>
        public static XRInteractionSimulator instance { get; private set; }

        /// <summary>
        /// Calls the methods in its invocation list when the singleton component instance is set during Awake
        /// or when the instance is destroyed during OnDestroy. The event argument is <see langword="true"/> when the instance is set,
        /// and <see langword="false"/> when the instance is destroyed.
        /// </summary>
        /// <remarks>
        /// Intended to be used by analytics.
        /// </remarks>
        /// <seealso cref="instance"/>
        internal static event Action<bool> instanceChanged;

        (Transform transform, Camera camera) m_CachedCamera;

        /// <summary>
        /// Current value of the x-axis when using translate.
        /// </summary>
        float m_TranslateXValue;

        /// <summary>
        /// Current value of the y-axis when using translate.
        /// </summary>
        float m_TranslateYValue;

        /// <summary>
        /// Current value of the z-axis when using translate.
        /// </summary>
        float m_TranslateZValue;

        bool m_ToggleMouseValue;
        Vector2 m_RotationDeltaValue;
        Vector2 m_MouseScrollValue;

        bool m_XConstraintValue;
        bool m_YConstraintValue;
        bool m_ZConstraintValue;
        bool m_ResetValue;

        Vector2 m_Axis2DValue;

        bool m_LeftControllerButtonsFrozen;
        bool m_RightControllerButtonsFrozen;
        ushort m_LeftControllerFrozenButtons;
        ushort m_RightControllerFrozenButtons;

        int m_LeftControllerInputModeIndex;
        int m_RightControllerInputModeIndex;
        int m_LeftHandExpressionIndex;
        int m_RightHandExpressionIndex;

        bool m_ToggleManipulateWaitingForReleaseBoth;
#if XR_HANDS_1_8_OR_NEWER
        bool m_LeftHandHotkeyToggled;
        bool m_RightHandHotkeyToggled;
#endif

        Vector3 m_LeftControllerEuler;
        Vector3 m_RightControllerEuler;
        Vector3 m_CenterEyeEuler;

        Vector3 m_ScreenToWorldPoint;
        Vector3 m_RaycastDirVector;
        Vector3 m_HitEndPoint;

#if ENABLE_VR || UNITY_GAMECORE
        XRSimulatedHMDState m_HMDState;
        XRSimulatedControllerState m_LeftControllerState;
        XRSimulatedControllerState m_RightControllerState;
#endif

        XRSimulatedHandState m_LeftHandState;
        XRSimulatedHandState m_RightHandState;

        TargetedDevices m_PreviousTargetedDevices;

        PhysicsScene m_LocalPhysicsScene;
        readonly RaycastHit[] m_RaycastHits = new RaycastHit[k_MaxRaycastHits];
        XRUIInputModule m_UIInputModule;
        PointerEventData m_UIPointerEventData;
        bool m_PerformingLeftPointAndClickGripInteraction;
        bool m_PerformingRightPointAndClickGripInteraction;
        bool m_PerformingLeftPointAndClickTriggerInteraction;
        bool m_PerformingRightPointAndClickTriggerInteraction;
        bool m_PerformingLeftQuickAction;
        bool m_PerformingRightQuickAction;
        bool m_InputModuleChangeLogged;
        bool m_CanUsePointAndClickControllers;
        bool m_CanUsePointAndClickHands;
        bool m_MouseRotationActive;
        float m_PreviousRaycastHitDistance;

        ISimulatorDeviceAimRaycastFilter m_DeviceAimRaycastFilter;

        XRInputModalityManager m_InputModalityManager;

        XROrigin m_XROrigin;
        bool m_CameraTransformUserConfigured;

#if XR_SIMULATION_AVAILABLE
        SimulationCameraPoseProvider m_SimulationCameraPoseProvider;
        Vector3 m_OriginalCameraOffsetObjectPosition;
        float m_OriginalCameraYOffset;
#endif

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        protected virtual void Awake()
        {
            if (instance == null)
            {
                instance = this;
                instanceChanged?.Invoke(true);
            }
            else if (instance != this)
            {
                Debug.LogWarning($"Another instance of XR Interaction Simulator already exists ({instance}), destroying {gameObject}.", this);
                Destroy(gameObject);
                return;
            }

            if (m_DeviceLifecycleManager == null)
                m_DeviceLifecycleManager = XRSimulatorUtility.FindCreateSimulatedDeviceLifecycleManager(gameObject);

            if (m_HandPlaybackManager == null)
                m_HandPlaybackManager = XRSimulatorUtility.FindCreateSimulatedHandPlaybackManager(gameObject);

            m_CameraTransformUserConfigured = m_CameraTransform != null;
            m_LocalPhysicsScene = gameObject.scene.GetPhysicsScene();

#if ENABLE_VR || UNITY_GAMECORE
            m_HMDState.Reset();
            m_LeftControllerState.Reset();
            m_RightControllerState.Reset();
            m_LeftControllerButtonsFrozen = false;
            m_RightControllerButtonsFrozen = false;
            m_LeftControllerFrozenButtons = 0;
            m_RightControllerFrozenButtons = 0;
            m_LeftHandState.Reset();
            m_RightHandState.Reset();

            // Adding offset to the controller/hand when starting simulation to move them away from the Camera position
            m_LeftControllerState.devicePosition = XRSimulatorUtility.leftDeviceDefaultInitialPosition;
            m_RightControllerState.devicePosition = XRSimulatorUtility.rightDeviceDefaultInitialPosition;
            m_LeftHandState.position = XRSimulatorUtility.leftDeviceDefaultInitialPosition;
            m_RightHandState.position = XRSimulatorUtility.rightDeviceDefaultInitialPosition;

#if XR_HANDS_1_1_OR_NEWER
            if (m_DefaultPointAndClickHandedness == Handedness.Left)
                m_CurrentState.targetedDeviceInput = TargetedDevices.FPS | TargetedDevices.LeftDevice;
            else
                m_CurrentState.targetedDeviceInput = TargetedDevices.FPS | TargetedDevices.RightDevice;
#else
            m_CurrentState.targetedDeviceInput = TargetedDevices.FPS | TargetedDevices.RightDevice;
#endif

            if (m_InteractionSimulatorUI != null)
                Instantiate(m_InteractionSimulatorUI, transform);
#else
            Debug.LogWarning("XR Interaction Simulator is not functional on platforms where ENABLE_VR is not defined.", this);
#endif
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        protected virtual void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;

            XRSimulatorUtility.FindCameraTransform(ref m_CachedCamera, ref m_CameraTransform);
            ComponentLocatorUtility<XROrigin>.TryFindComponent(out m_XROrigin);
            ResolveCameraFallback();

#if XR_HANDS_1_1_OR_NEWER
            if (m_DeviceLifecycleManager != null)
                m_DeviceLifecycleManager.deviceModeChanged += OnDeviceModeChanged;
#endif

            ComponentLocatorUtility<XRInputModalityManager>.TryFindComponent(out m_InputModalityManager);

            m_CanUsePointAndClickControllers = FindLeftRightControllers();
            if (!m_CanUsePointAndClickControllers)
                Debug.LogWarning("XR Interaction Simulator could not detect controllers. Point-and-click functionality will be disabled for controllers. If you wish to use this functionality, please check the InputModalityManager configuration or set the LeftControllerTransform or RightControllerTransform manually.", this);

            m_CanUsePointAndClickHands = FindLeftRightHands();
            if (!m_CanUsePointAndClickHands)
                Debug.LogWarning("XR Interaction Simulator could not detect hands. Point-and-click functionality will be disabled for hands. If you wish to use this functionality, please check the InputModalityManager configuration or set the LeftHandAimTransform or RightHandAimTransform manually.", this);

            m_DeviceAimRaycastFilter = new XRSimulatorDeviceAimRaycastFilter(
                () => new SimulatorDeviceAimState(m_DeviceAimCameraRadius, m_CameraTransform != null ? Vector3.Distance(m_ScreenToWorldPoint, m_CameraTransform.position) : 0f, currentState.manipulatingLeftController, currentState.manipulatingRightController, currentState.manipulatingLeftHand, currentState.manipulatingRightHand, m_InputModalityManager));

#if ENABLE_VR || UNITY_GAMECORE
#if XR_SIMULATION_AVAILABLE && XR_MANAGEMENT_4_0_OR_NEWER
            ApplyXRSimulationOffsets();
#endif
#endif
            InitializeControllerHandActions();

            if (m_HandPlaybackManager.simulatedHandExpressions.Count > 0)
                CycleQuickActionHandExpression();
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        protected virtual void OnDisable()
        {
            RestoreInputModuleInput();
            SceneManager.sceneLoaded -= OnSceneLoaded;

#if XR_HANDS_1_1_OR_NEWER
            if (m_DeviceLifecycleManager != null)
                m_DeviceLifecycleManager.deviceModeChanged -= OnDeviceModeChanged;
#endif

#if ENABLE_VR || UNITY_GAMECORE
#if XR_SIMULATION_AVAILABLE
            RestoreXRSimulationOffsets();
#endif
#endif
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshSceneReferences();
        }

        // Finds the camera, XR Origin, and devices again, and resets the simulated device poses if the XR Origin
        // was destroyed or replaced.
        void RefreshSceneReferences()
        {
            XRSimulatorUtility.FindCameraTransform(ref m_CachedCamera, ref m_CameraTransform);

            ComponentLocatorUtility<XRInputModalityManager>.TryFindComponent(out m_InputModalityManager);

#if (ENABLE_VR || UNITY_GAMECORE) && XR_SIMULATION_AVAILABLE && XR_MANAGEMENT_4_0_OR_NEWER
            RestoreXRSimulationOffsets();
#endif

            var previousXROrigin = m_XROrigin;
            ComponentLocatorUtility<XROrigin>.TryFindComponent(out m_XROrigin);
            ResolveCameraFallback();

#if ENABLE_VR || UNITY_GAMECORE
            // The simulated device poses are relative to the XR Origin. If it was destroyed or replaced,
            // reset the poses so the camera starts at the new XR Origin instead of keeping the previous offset.
            // A destroyed XR Origin compares equal to null, so check for that separately from a replaced one.
            if (previousXROrigin is not null && (previousXROrigin == null || m_XROrigin != previousXROrigin))
                ResetDevicePoses();
#endif

            m_CanUsePointAndClickControllers = FindLeftRightControllers();
            m_CanUsePointAndClickHands = FindLeftRightHands();

#if ENABLE_VR || UNITY_GAMECORE
#if XR_SIMULATION_AVAILABLE && XR_MANAGEMENT_4_0_OR_NEWER
            ApplyXRSimulationOffsets();
#endif
#endif
        }

        void ResolveCameraFallback()
        {
            if (!m_CameraTransformUserConfigured && m_CameraTransform != null && m_CameraTransform.parent == null &&
                m_XROrigin != null && m_XROrigin.Camera != null)
            {
                m_CameraTransform = m_XROrigin.Camera.transform;
                m_CachedCamera = (m_CameraTransform, m_XROrigin.Camera);
            }
        }

#if ENABLE_VR || UNITY_GAMECORE
        void ResetDevicePoses()
        {
            m_HMDState.Reset();
            m_CenterEyeEuler = Vector3.zero;

            m_LeftControllerState.devicePosition = XRSimulatorUtility.leftDeviceDefaultInitialPosition;
            m_LeftControllerState.deviceRotation = Quaternion.identity;
            m_LeftControllerEuler = Vector3.zero;
            m_RightControllerState.devicePosition = XRSimulatorUtility.rightDeviceDefaultInitialPosition;
            m_RightControllerState.deviceRotation = Quaternion.identity;
            m_RightControllerEuler = Vector3.zero;

            m_LeftHandState.position = XRSimulatorUtility.leftDeviceDefaultInitialPosition;
            m_LeftHandState.rotation = Quaternion.identity;
            m_LeftHandState.euler = Vector3.zero;
            m_RightHandState.position = XRSimulatorUtility.rightDeviceDefaultInitialPosition;
            m_RightHandState.rotation = Quaternion.identity;
            m_RightHandState.euler = Vector3.zero;
        }

        void OffsetAllDevicePositions(Vector3 offset)
        {
            m_HMDState.centerEyePosition += offset;
            m_LeftControllerState.devicePosition += offset;
            m_RightControllerState.devicePosition += offset;
            m_LeftHandState.position += offset;
            m_RightHandState.position += offset;
        }

#if XR_SIMULATION_AVAILABLE
        void RestoreXRSimulationOffsets()
        {
            if (m_SimulationCameraPoseProvider != null)
                m_SimulationCameraPoseProvider.enabled = true;

            if (m_OriginalCameraYOffset != 0f)
                OffsetAllDevicePositions(new Vector3(0f, -m_OriginalCameraYOffset, 0f));

            if (m_XROrigin != null)
            {
                if (m_XROrigin.CameraFloorOffsetObject != null)
                    m_XROrigin.CameraFloorOffsetObject.transform.position = m_OriginalCameraOffsetObjectPosition;

                m_XROrigin.CameraYOffset = m_OriginalCameraYOffset;
            }

            m_OriginalCameraYOffset = 0f;
            m_OriginalCameraOffsetObjectPosition = Vector3.zero;
        }

#if XR_MANAGEMENT_4_0_OR_NEWER
        void ApplyXRSimulationOffsets()
        {
            if (!XRSimulatorUtility.XRSimulationLoaderEnabledForEditorPlayMode())
                return;

            if (m_XROrigin != null)
            {
                var appliedOffsets = false;

                if (m_XROrigin.CameraYOffset != 0)
                {
                    OffsetAllDevicePositions(new Vector3(0f, m_XROrigin.CameraYOffset, 0f));
                    m_OriginalCameraYOffset = m_XROrigin.CameraYOffset;
                    m_XROrigin.CameraYOffset = 0f;
                    appliedOffsets = true;
                }

                if (m_XROrigin.CameraFloorOffsetObject != null && m_XROrigin.CameraFloorOffsetObject.transform.position != Vector3.zero)
                {
                    m_OriginalCameraOffsetObjectPosition = m_XROrigin.CameraFloorOffsetObject.transform.position;
                    m_XROrigin.CameraFloorOffsetObject.transform.position = Vector3.zero;
                    appliedOffsets = true;
                }

                if (appliedOffsets)
                {
                    Debug.LogWarning("Override XR Simulation Input is enabled and either the XR Origin's Camera Y Offset or the XR Origin's" +
                        " Camera Floor Offset Object's position is set to a non-zero value. Due to the way XR Simulation applies its transformations," +
                        " the offsets will be set to zero and the Camera Y Offset will be applied directly to the simulated camera and devices during Play mode.", this);
                }
            }

            m_SimulationCameraPoseProvider = null;
            if (ComponentLocatorUtility<SimulationCameraPoseProvider>.TryFindComponent(out m_SimulationCameraPoseProvider))
                m_SimulationCameraPoseProvider.enabled = false;
        }
#endif
#endif
#endif

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        protected virtual void OnDestroy()
        {
            if (instance == this)
                instanceChanged?.Invoke(false);
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        protected virtual void Update()
        {
            // The XR Origin can also be destroyed outside of a scene load, for example when a project respawns it.
            if (m_XROrigin is not null && m_XROrigin == null)
                RefreshSceneReferences();

#if ENABLE_VR || UNITY_GAMECORE
            PreprocessSimulatorState();
#endif
            ReadInputValues();

            HandleLeftOrRightDeviceToggle();

            if (m_CycleDevicesInput.ReadWasPerformedThisFrame())
                CycleTargetDevices();

            if (m_CycleQuickActionInput.ReadWasPerformedThisFrame() && !m_CurrentState.manipulatingFPS && !m_CurrentState.manipulatingHMD)
                CycleQuickAction();

            if (m_ToggleManipulateHeadInput.ReadWasPerformedThisFrame())
                HandleHMDToggle();

            if (m_TogglePerformQuickActionInput.ReadWasPerformedThisFrame())
                PerformQuickAction();

            HandlePointAndClickActive();

            ProcessPoseInput();
            ProcessPointAndClick();
            ProcessControlInput();
            ProcessHandExpressionInput();
            ProcessHandExpressionPlayback();

#if ENABLE_VR || UNITY_GAMECORE
            m_DeviceLifecycleManager.ApplyHandState(m_LeftHandState, m_RightHandState);
            m_DeviceLifecycleManager.ApplyHMDState(m_HMDState);
            m_DeviceLifecycleManager.ApplyControllerState(m_LeftControllerState, m_RightControllerState);

            UpdateSimulatorState();
#endif

#if XR_SIMULATION_AVAILABLE
            if (m_SimulationCameraPoseProvider != null)
                m_SimulationCameraPoseProvider.transform.SetWorldPose(m_CameraTransform.GetWorldPose());
#endif
        }

        void PreprocessSimulatorState()
        {
#if ENABLE_VR || UNITY_GAMECORE
            m_PreviousState.CopyFrom(m_CurrentState);

            m_CurrentState.deviceMode = m_DeviceLifecycleManager.deviceMode;
#endif
        }

        void UpdateSimulatorState()
        {
#if ENABLE_VR || UNITY_GAMECORE
            // Scroll drives forward/backward and suppresses everything else.
            // Mouse rotation suppresses keyboard translation
            var hasScroll = m_ToggleMouseValue && m_MouseScrollValue != Vector2.zero;

            // Translation
            m_CurrentState.isTranslatingForward = hasScroll ? m_MouseScrollValue.y > 0f : (!m_MouseRotationActive && m_TranslateZValue > 0f);
            m_CurrentState.isTranslatingBackward = hasScroll ? m_MouseScrollValue.y < 0f : (!m_MouseRotationActive && m_TranslateZValue < 0f);
            m_CurrentState.isTranslatingRight = !hasScroll && !m_MouseRotationActive && m_TranslateXValue > 0f;
            m_CurrentState.isTranslatingLeft = !hasScroll && !m_MouseRotationActive && m_TranslateXValue < 0f;
            m_CurrentState.isTranslatingUp = !hasScroll && !m_MouseRotationActive && m_TranslateYValue > 0f;
            m_CurrentState.isTranslatingDown = !hasScroll && !m_MouseRotationActive && m_TranslateYValue < 0f;

            // Rotation
            m_CurrentState.isRotatingRight = !hasScroll && m_RotationDeltaValue.x > 0f;
            m_CurrentState.isRotatingLeft = !hasScroll && m_RotationDeltaValue.x < 0f;
            m_CurrentState.isRotatingUp = !hasScroll && m_RotationDeltaValue.y > 0f;
            m_CurrentState.isRotatingDown = !hasScroll && m_RotationDeltaValue.y < 0f;

            // Action State
            m_CurrentState.performingLeftQuickAction = m_PerformingLeftQuickAction;
            m_CurrentState.performingRightQuickAction = m_PerformingRightQuickAction;
            m_CurrentState.leftDeviceHotkeyModifierPressed = m_LeftDeviceActionsInput.ReadIsPerformed();

            // Controllers
            var hotkeys = HeldHotkeyButtons.None;
            if (m_TriggerInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.Trigger;
            if (m_GripInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.Grip;
            if (m_PrimaryButtonInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.PrimaryButton;
            if (m_SecondaryButtonInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.SecondaryButton;
            if (m_MenuInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.Menu;
            if (m_Primary2DAxisClickInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.Primary2DAxisClick;
            if (m_Secondary2DAxisClickInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.Secondary2DAxisClick;
            if (m_Primary2DAxisTouchInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.Primary2DAxisTouch;
            if (m_Secondary2DAxisTouchInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.Secondary2DAxisTouch;
            if (m_PrimaryTouchInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.PrimaryTouch;
            if (m_SecondaryTouchInput.ReadIsPerformed()) hotkeys |= HeldHotkeyButtons.SecondaryTouch;
            m_CurrentState.activeControllerHotkeyButtons = hotkeys;

            // If the hotkey for the active quick action is pressed directly, clear the toggle state
            if (m_CurrentState.deviceMode == SimulatedDeviceLifecycleManager.DeviceMode.Controller)
            {
                if (m_PerformingLeftQuickAction && (hotkeys & m_CurrentState.leftControllerInputMode.AsHeldHotkeyButton()) != 0)
                    m_PerformingLeftQuickAction = false;
                if (m_PerformingRightQuickAction && (hotkeys & m_CurrentState.rightControllerInputMode.AsHeldHotkeyButton()) != 0)
                    m_PerformingRightQuickAction = false;
                m_CurrentState.performingLeftQuickAction = m_PerformingLeftQuickAction;
                m_CurrentState.performingRightQuickAction = m_PerformingRightQuickAction;
            }

            // Hands
            m_CurrentState.handExpressionToggleHeld = false;
            foreach (var expression in m_HandPlaybackManager.simulatedHandExpressions)
            {
                if (expression.toggleInput.ReadIsPerformed())
                {
                    m_CurrentState.handExpressionToggleHeld = true;
                    break;
                }
            }
#endif
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        [Conditional("UNITY_EDITOR")]
        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(m_ScreenToWorldPoint, m_HitEndPoint);
        }

        /// <summary>
        /// Process input from the user and update the state of manipulated device(s)
        /// related to position and rotation.
        /// </summary>
        protected virtual void ProcessPoseInput()
        {
#if ENABLE_VR || UNITY_GAMECORE
            SetTrackedStates();

            if (m_CurrentState.targetedDeviceInput == TargetedDevices.None)
                return;

            if (!XRSimulatorUtility.FindCameraTransform(ref m_CachedCamera, ref m_CameraTransform))
                return;

            var cameraParent = m_CameraTransform.parent;
            var cameraParentRotation = cameraParent != null ? cameraParent.rotation : Quaternion.identity;
            var inverseCameraParentRotation = Quaternion.Inverse(cameraParentRotation);

            // If we are not manipulating any input, manipulate the devices as an FPS controller.
            // It allows the player to translate along the ground and rotate while keeping the controllers in front,
            // essentially rotating the HMD and both controllers around a common pivot rather than local to each.
            // Time delay as a workaround to avoid large mouse deltas on the first frame.
            if (m_CurrentState.manipulatingFPS && Time.time > 1f)
            {
                // Translation, with scroll contribution to the forward direction
                var xTranslateInput = m_TranslateXValue * m_TranslateXSpeed * m_BodyTranslateMultiplier * Time.deltaTime;
                var yTranslateInput = m_TranslateYValue * m_TranslateYSpeed * m_BodyTranslateMultiplier * Time.deltaTime;
                var zTranslateInput = (m_TranslateZValue + m_MouseScrollValue.y) * m_TranslateZSpeed * m_BodyTranslateMultiplier * Time.deltaTime;
                var translationInDeviceSpace = XRSimulatorUtility.GetTranslationInDeviceSpace(xTranslateInput, yTranslateInput, zTranslateInput,
                    m_CameraTransform, cameraParentRotation, inverseCameraParentRotation);

                // Modify both controllers and hands in FPS mode no matter the device mode of the simulator
                // because we want to keep the devices in front. If we only updated one set, switching the mode
                // to the other would have the other devices no longer in front in the same relative position,
                // which is probably not what the user wants.
                m_LeftControllerState.devicePosition += translationInDeviceSpace;
                m_RightControllerState.devicePosition += translationInDeviceSpace;
                m_LeftHandState.position += translationInDeviceSpace;
                m_RightHandState.position += translationInDeviceSpace;

                m_HMDState.centerEyePosition += translationInDeviceSpace;
                m_HMDState.devicePosition = m_HMDState.centerEyePosition;

                // Rotation
                var scaledRotationDeltaInput =
                    new Vector2(m_RotationDeltaValue.x * m_RotateXSensitivity,
                        m_RotationDeltaValue.y * m_RotateYSensitivity * (m_RotateYInvert ? 1f : -1f));

                Vector3 anglesDelta;
                if (m_XConstraintValue && !m_YConstraintValue && !m_ZConstraintValue) // X
                    anglesDelta = new Vector3(-scaledRotationDeltaInput.x + scaledRotationDeltaInput.y, 0f, 0f);
                else if (!m_XConstraintValue && m_YConstraintValue && !m_ZConstraintValue) // Y
                    anglesDelta = new Vector3(0f, scaledRotationDeltaInput.x + -scaledRotationDeltaInput.y, 0f);
                else
                    anglesDelta = new Vector3(scaledRotationDeltaInput.y, scaledRotationDeltaInput.x, 0f);

                m_CenterEyeEuler += anglesDelta;
                // Avoid awkward pitch angles
                m_CenterEyeEuler.x = Mathf.Clamp(m_CenterEyeEuler.x, -XRSimulatorUtility.cameraMaxXAngle, XRSimulatorUtility.cameraMaxXAngle);
                m_HMDState.centerEyeRotation = Quaternion.Euler(m_CenterEyeEuler);
                m_HMDState.deviceRotation = m_HMDState.centerEyeRotation;

                var controllerRotationDelta = Quaternion.AngleAxis(anglesDelta.y, Quaternion.Euler(0f, m_CenterEyeEuler.y, 0f) * Vector3.up);
                var pivotPoint = m_HMDState.centerEyePosition;

                // Controllers
                m_LeftControllerState.devicePosition = controllerRotationDelta * (m_LeftControllerState.devicePosition - pivotPoint) + pivotPoint;
                m_LeftControllerState.deviceRotation = controllerRotationDelta * m_LeftControllerState.deviceRotation;
                m_RightControllerState.devicePosition = controllerRotationDelta * (m_RightControllerState.devicePosition - pivotPoint) + pivotPoint;
                m_RightControllerState.deviceRotation = controllerRotationDelta * m_RightControllerState.deviceRotation;

                // Replace euler angle representation with the updated value to make sure
                // the rotation of the controller doesn't jump when manipulating them not in FPS mode.
                m_LeftControllerEuler = m_LeftControllerState.deviceRotation.eulerAngles;
                m_RightControllerEuler = m_RightControllerState.deviceRotation.eulerAngles;

                // Hands
                m_LeftHandState.position = controllerRotationDelta * (m_LeftHandState.position - pivotPoint) + pivotPoint;
                m_LeftHandState.rotation = controllerRotationDelta * m_LeftHandState.rotation;
                m_RightHandState.position = controllerRotationDelta * (m_RightHandState.position - pivotPoint) + pivotPoint;
                m_RightHandState.rotation = controllerRotationDelta * m_RightHandState.rotation;

                m_LeftHandState.euler = m_LeftHandState.rotation.eulerAngles;
                m_RightHandState.euler = m_RightHandState.rotation.eulerAngles;
            }
            else if (!m_CurrentState.manipulatingFPS)
            {
                var xTranslateInput = m_TranslateXValue * m_TranslateXSpeed * m_BodyTranslateMultiplier * Time.deltaTime;
                var yTranslateInput = m_TranslateYValue * m_TranslateYSpeed * m_BodyTranslateMultiplier * Time.deltaTime;
                var zTranslateInput = m_TranslateZValue * m_TranslateZSpeed * m_BodyTranslateMultiplier * Time.deltaTime;
                var deltaPosition = XRSimulatorUtility.GetTranslationInDeviceSpace(xTranslateInput, yTranslateInput, zTranslateInput, m_CameraTransform, cameraParentRotation, inverseCameraParentRotation);

                var scaledRotationDeltaInput =
                    new Vector2(m_RotationDeltaValue.x * m_RotateXSensitivity,
                        m_RotationDeltaValue.y * m_RotateYSensitivity * (m_RotateYInvert ? 1f : -1f));

                Vector3 anglesDelta;
                if (m_XConstraintValue && !m_YConstraintValue && m_ZConstraintValue) // XZ
                    anglesDelta = new Vector3(scaledRotationDeltaInput.y, 0f, -scaledRotationDeltaInput.x);
                else if (!m_XConstraintValue && m_YConstraintValue && m_ZConstraintValue) // YZ
                    anglesDelta = new Vector3(0f, scaledRotationDeltaInput.x, -scaledRotationDeltaInput.y);
                else if (m_XConstraintValue && !m_YConstraintValue && !m_ZConstraintValue) // X
                    anglesDelta = new Vector3(-scaledRotationDeltaInput.x + scaledRotationDeltaInput.y, 0f, 0f);
                else if (!m_XConstraintValue && m_YConstraintValue && !m_ZConstraintValue) // Y
                    anglesDelta = new Vector3(0f, scaledRotationDeltaInput.x + -scaledRotationDeltaInput.y, 0f);
                else if (!m_XConstraintValue && !m_YConstraintValue && m_ZConstraintValue) // Z
                    anglesDelta = new Vector3(0f, 0f, -scaledRotationDeltaInput.x + -scaledRotationDeltaInput.y);
                else
                    anglesDelta = new Vector3(scaledRotationDeltaInput.y, scaledRotationDeltaInput.x, 0f);

                // Scroll contribution
                anglesDelta += new Vector3(0f, 0f, m_MouseScrollValue.y * k_MouseScrollSensitivity * m_MouseScrollRotateSensitivity);

                if (m_CurrentState.manipulatingLeftController)
                {
                    var deltaRotation = XRSimulatorUtility.GetDeltaRotation(m_TranslateSpace, m_LeftControllerState, inverseCameraParentRotation);
                    m_LeftControllerState.devicePosition += deltaRotation * deltaPosition;

                    if (!m_PointAndClickActive)
                    {
                        m_LeftControllerEuler += anglesDelta;
                        m_LeftControllerState.deviceRotation = Quaternion.Euler(m_LeftControllerEuler);
                    }
                }

                if (m_CurrentState.manipulatingRightController)
                {
                    var deltaRotation = XRSimulatorUtility.GetDeltaRotation(m_TranslateSpace, m_RightControllerState, inverseCameraParentRotation);
                    m_RightControllerState.devicePosition += deltaRotation * deltaPosition;

                    if (!m_PointAndClickActive)
                    {
                        m_RightControllerEuler += anglesDelta;
                        m_RightControllerState.deviceRotation = Quaternion.Euler(m_RightControllerEuler);
                    }
                }

                if (m_CurrentState.manipulatingLeftHand)
                {
                    var deltaRotation = XRSimulatorUtility.GetDeltaRotation(m_TranslateSpace, m_LeftHandState, inverseCameraParentRotation);
                    m_LeftHandState.position += deltaRotation * deltaPosition;

                    if (!m_PointAndClickActive)
                    {
                        m_LeftHandState.euler += anglesDelta;
                        m_LeftHandState.rotation = Quaternion.Euler(m_LeftHandState.euler);
                    }
                }

                if (m_CurrentState.manipulatingRightHand)
                {
                    var deltaRotation = XRSimulatorUtility.GetDeltaRotation(m_TranslateSpace, m_RightHandState, inverseCameraParentRotation);
                    m_RightHandState.position += deltaRotation * deltaPosition;

                    if (!m_PointAndClickActive)
                    {
                        m_RightHandState.euler += anglesDelta;
                        m_RightHandState.rotation = Quaternion.Euler(m_RightHandState.euler);
                    }
                }

                if (m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.HMD))
                {
                    var deltaRotation = XRSimulatorUtility.GetDeltaRotation(m_TranslateSpace, m_HMDState, inverseCameraParentRotation);
                    m_HMDState.centerEyePosition += deltaRotation * deltaPosition;
                    m_HMDState.devicePosition = m_HMDState.centerEyePosition;

                    if (!m_PointAndClickActive)
                    {
                        m_CenterEyeEuler += anglesDelta;
                        m_HMDState.centerEyeRotation = Quaternion.Euler(m_CenterEyeEuler);
                        m_HMDState.deviceRotation = m_HMDState.centerEyeRotation;
                    }
                }

                if (m_PointAndClickActive && (m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.HMD) || m_CurrentState.manipulatingLeftDevice || m_CurrentState.manipulatingRightDevice))
                {
                    m_CenterEyeEuler += anglesDelta;
                    m_HMDState.centerEyeRotation = Quaternion.Euler(m_CenterEyeEuler);
                    m_HMDState.deviceRotation = m_HMDState.centerEyeRotation;
                }
            }

            // Reset
            if (m_ResetValue)
            {
                var headForward = (m_HMDState.deviceRotation * Vector3.forward) * k_DeviceForwardOffsetAmount;
                var downOffset = (m_HMDState.deviceRotation * Vector3.down) * k_DeviceDownOffsetAmount;
                var leftControllerOffset = (m_HMDState.deviceRotation * Vector3.left) * k_DeviceLeftRightOffsetAmount;
                var rightControllerOffset = (m_HMDState.deviceRotation * Vector3.right) * k_DeviceLeftRightOffsetAmount;

                // Controllers
                // We reset both position and rotation, so axis constraint is ignored
                m_LeftControllerState.devicePosition = m_HMDState.devicePosition + headForward + downOffset + leftControllerOffset;
                m_RightControllerState.devicePosition = m_HMDState.devicePosition + headForward + downOffset + rightControllerOffset;

                m_LeftControllerEuler = m_HMDState.deviceRotation.eulerAngles;
                m_LeftControllerState.deviceRotation = m_HMDState.deviceRotation;

                m_RightControllerEuler = m_HMDState.deviceRotation.eulerAngles;
                m_RightControllerState.deviceRotation = m_HMDState.deviceRotation;

                // Hands
                m_LeftHandState.position = m_HMDState.devicePosition + headForward + downOffset + leftControllerOffset;
                m_RightHandState.position = m_HMDState.devicePosition + headForward + downOffset + rightControllerOffset;

                m_LeftHandState.euler = m_HMDState.deviceRotation.eulerAngles;
                m_LeftHandState.rotation = m_HMDState.deviceRotation;

                m_RightHandState.euler = m_HMDState.deviceRotation.eulerAngles;
                m_RightHandState.rotation = m_HMDState.deviceRotation;
            }
#endif
        }

        /// <summary>
        /// Process input from the user and update the state of manipulated controller device(s)
        /// related to input controls.
        /// </summary>
        protected virtual void ProcessControlInput()
        {
#if ENABLE_VR || UNITY_GAMECORE
            if (m_CurrentState.deviceMode != SimulatedDeviceLifecycleManager.DeviceMode.Controller)
                return;

            if (m_CurrentState.targetedDeviceInput != m_PreviousState.targetedDeviceInput)
            {
                UpdateControllerFreezeState(m_PreviousState.manipulatingRightDevice, m_CurrentState.manipulatingRightDevice,
                    ref m_RightControllerButtonsFrozen, ref m_RightControllerFrozenButtons, ref m_RightControllerState,
                    m_PerformingRightPointAndClickGripInteraction, m_PerformingRightPointAndClickTriggerInteraction);
                UpdateControllerFreezeState(m_PreviousState.manipulatingLeftDevice, m_CurrentState.manipulatingLeftDevice,
                    ref m_LeftControllerButtonsFrozen, ref m_LeftControllerFrozenButtons, ref m_LeftControllerState,
                    m_PerformingLeftPointAndClickGripInteraction, m_PerformingLeftPointAndClickTriggerInteraction);
            }

            var shiftHeld = m_LeftDeviceActionsInput.ReadIsPerformed();

            if (!shiftHeld && m_PreviousState.leftDeviceHotkeyModifierPressed && !m_LeftControllerButtonsFrozen)
                ClearControllerButtonInput(ref m_LeftControllerState);
            else if (shiftHeld && !m_PreviousState.leftDeviceHotkeyModifierPressed && !m_RightControllerButtonsFrozen)
                ClearControllerButtonInput(ref m_RightControllerState);

            if (shiftHeld)
            {
                ProcessButtonControlInput(ref m_LeftControllerState);
                ApplyFrozenButtonState(ref m_LeftControllerState, m_LeftControllerButtonsFrozen, ref m_LeftControllerFrozenButtons);
                ProcessAxis2DControlInput(ref m_LeftControllerState);
            }
            else
            {
                ProcessButtonControlInput(ref m_RightControllerState);
                ApplyFrozenButtonState(ref m_RightControllerState, m_RightControllerButtonsFrozen, ref m_RightControllerFrozenButtons);
                ProcessAxis2DControlInput(ref m_RightControllerState);
            }

            if (!m_CurrentState.manipulatingLeftController)
                ProcessAnalogButtonControlInput(ref m_LeftControllerState);

            if (!m_CurrentState.manipulatingRightController)
                ProcessAnalogButtonControlInput(ref m_RightControllerState);
#endif
        }

        void ProcessHandExpressionInput()
        {
#if XR_HANDS_1_1_OR_NEWER
            if (m_DeviceLifecycleManager == null || m_CurrentState.deviceMode != SimulatedDeviceLifecycleManager.DeviceMode.Hand)
                return;

            if (m_HandPlaybackManager.restingHandExpression != null && m_HandPlaybackManager.restingHandExpression.toggleInput != null &&
                m_HandPlaybackManager.restingHandExpression.toggleInput.ReadWasPerformedThisFrame())
            {
                ProcessToggledHandExpressionInput(m_HandPlaybackManager.restingHandExpression, 0);
                return;
            }

            for (var index = 0; index < m_HandPlaybackManager.simulatedHandExpressions.Count; ++index)
            {
                var simulatedExpression = m_HandPlaybackManager.simulatedHandExpressions[index];
                if (simulatedExpression.toggleInput.ReadWasPerformedThisFrame())
                    ProcessToggledHandExpressionInput(simulatedExpression, index);
            }
#endif
        }

        void ProcessToggledHandExpressionInput(SimulatedHandExpression handExpression, int index)
        {
            if (m_LeftDeviceActionsInput.ReadIsPerformed())
            {
#if XR_HANDS_1_8_OR_NEWER
                m_LeftHandHotkeyToggled = true;
#endif
                m_CurrentState.leftHandExpression = handExpression;
                m_LeftHandExpressionIndex = index;
                ToggleHandExpression(true, false);
            }
            else
            {
#if XR_HANDS_1_8_OR_NEWER
                m_RightHandHotkeyToggled = true;
#endif
                m_CurrentState.rightHandExpression = handExpression;
                m_RightHandExpressionIndex = index;
                ToggleHandExpression(false, true);
            }
        }

        void ProcessHandExpressionPlayback()
        {
#if XR_HANDS_1_8_OR_NEWER
            if (m_HandPlaybackManager == null)
                return;

            m_HandPlaybackManager.ProcessHandSequencePlayback(Handedness.Left);
            m_HandPlaybackManager.ProcessHandSequencePlayback(Handedness.Right);
#endif
        }

        void ToggleHandExpression(bool leftHand, bool rightHand)
        {
#if XR_HANDS_1_8_OR_NEWER
            if (m_DeviceLifecycleManager == null || m_DeviceLifecycleManager.handSubsystem == null)
                return;

            if (leftHand)
            {
                m_HandPlaybackManager.ToggleHandPlayback(m_CurrentState.leftHandExpression, m_LeftHandHotkeyToggled, Handedness.Left);
                m_LeftHandHotkeyToggled = false;
            }

            if (rightHand)
            {
                m_HandPlaybackManager.ToggleHandPlayback(m_CurrentState.rightHandExpression, m_RightHandHotkeyToggled, Handedness.Right);
                m_RightHandHotkeyToggled = false;
            }
#endif
        }

#if ENABLE_VR || UNITY_GAMECORE || PACKAGE_DOCS_GENERATION
        /// <summary>
        /// Process input from the user and update the state of manipulated controller device(s)
        /// related to 2D Axis input controls.
        /// </summary>
        protected virtual void ProcessAxis2DControlInput(ref XRSimulatedControllerState controllerState)
        {
            if ((axis2DTargets & Axis2DTargets.Primary2DAxis) != 0)
            {
                controllerState.primary2DAxis = m_Axis2DValue;
            }

            if ((axis2DTargets & Axis2DTargets.Secondary2DAxis) != 0)
            {
                controllerState.secondary2DAxis = m_Axis2DValue;
            }
        }

        /// <summary>
        /// Process input from the user and update the state of manipulated controller device(s)
        /// related to button input controls.
        /// </summary>
        /// <param name="controllerState">The controller state that will be processed.</param>
        protected virtual void ProcessButtonControlInput(ref XRSimulatedControllerState controllerState)
        {
            if (m_GripInput.ReadIsPerformed())
            {
                controllerState.grip = m_GripAmount;
                controllerState.WithButton(ControllerButton.GripButton);
            }
            else if (m_GripInput.ReadWasCompletedThisFrame())
            {
                controllerState.grip = 0f;
                controllerState.WithButton(ControllerButton.GripButton, false);
            }

            if (m_TriggerInput.ReadIsPerformed())
            {
                controllerState.trigger = m_TriggerAmount;
                controllerState.WithButton(ControllerButton.TriggerButton);
            }
            else if (m_TriggerInput.ReadWasCompletedThisFrame())
            {
                controllerState.trigger = 0f;
                controllerState.WithButton(ControllerButton.TriggerButton, false);
            }

            if (m_PrimaryButtonInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.PrimaryButton);
            else if (m_PrimaryButtonInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.PrimaryButton, false);

            if (m_SecondaryButtonInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.SecondaryButton);
            else if (m_SecondaryButtonInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.SecondaryButton, false);

            if (m_MenuInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.MenuButton);
            else if (m_MenuInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.MenuButton, false);

            if (m_Primary2DAxisClickInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.Primary2DAxisClick);
            else if (m_Primary2DAxisClickInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.Primary2DAxisClick, false);

            if (m_Secondary2DAxisClickInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.Secondary2DAxisClick);
            else if (m_Secondary2DAxisClickInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.Secondary2DAxisClick, false);

            if (m_Primary2DAxisTouchInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.Primary2DAxisTouch);
            else if (m_Primary2DAxisTouchInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.Primary2DAxisTouch, false);

            if (m_Secondary2DAxisTouchInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.Secondary2DAxisTouch);
            else if (m_Secondary2DAxisTouchInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.Secondary2DAxisTouch, false);

            if (m_PrimaryTouchInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.PrimaryTouch);
            else if (m_PrimaryTouchInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.PrimaryTouch, false);

            if (m_SecondaryTouchInput.ReadIsPerformed())
                controllerState.WithButton(ControllerButton.SecondaryTouch);
            else if (m_SecondaryTouchInput.ReadWasCompletedThisFrame())
                controllerState.WithButton(ControllerButton.SecondaryTouch, false);
        }

        /// <summary>
        /// Update the state of manipulated controller device related to analog values only.
        /// This is used to adjust the grip and trigger values when the user adjusts the slider
        /// when not manipulating the device.
        /// </summary>
        /// <param name="controllerState">The controller state that will be processed.</param>
        protected virtual void ProcessAnalogButtonControlInput(ref XRSimulatedControllerState controllerState)
        {
            if (controllerState.HasButton(ControllerButton.GripButton))
                controllerState.grip = m_GripAmount;

            if (controllerState.HasButton(ControllerButton.TriggerButton))
                controllerState.trigger = m_TriggerAmount;
        }
#endif

        /// <summary>
        /// Gets a <see cref="Vector3"/> that can be multiplied component-wise with another <see cref="Vector3"/>
        /// to reset components of the <see cref="Vector3"/>, based on axis constraint inputs.
        /// </summary>
        /// <returns>Returns a <see cref="Vector3"/> mask used to reset the components of another <see cref="Vector3"/>.</returns>
        /// <seealso cref="resetInput"/>
        /// <seealso cref="xConstraintInput"/>
        /// <seealso cref="yConstraintInput"/>
        /// <seealso cref="zConstraintInput"/>
        protected Vector3 GetResetScale()
        {
            return m_XConstraintValue || m_YConstraintValue || m_ZConstraintValue
                ? new Vector3(m_XConstraintValue ? 0f : 1f, m_YConstraintValue ? 0f : 1f, m_ZConstraintValue ? 0f : 1f)
                : Vector3.zero;
        }

        /// <summary>
        /// Reads any new values from the input readers and applies it to the corresponding value or state properties
        /// for further processing.
        /// </summary>
        protected virtual void ReadInputValues()
        {
#if ENABLE_VR || UNITY_GAMECORE
            // Translation & Rotation
            m_TranslateXValue = m_TranslateXInput.ReadValue();
            m_TranslateYValue = m_TranslateYInput.ReadValue();
            m_TranslateZValue = m_TranslateZInput.ReadValue();
            m_RotationDeltaValue = m_KeyboardRotationDeltaInput.ReadValue();

            m_ToggleMouseValue = m_ToggleMouseInput.ReadIsPerformed();
            if (m_ToggleMouseValue)
            {
                var mouseRotationValue = m_MouseRotationDeltaInput.ReadValue();
                m_MouseRotationActive = mouseRotationValue != Vector2.zero;

                if (m_MouseRotationActive)
                    m_RotationDeltaValue = mouseRotationValue;

                m_MouseScrollValue = ScrollUtility.GetNormalized(m_MouseScrollInput.ReadValue());
            }
            else
            {
                m_MouseRotationActive = false;
                m_MouseScrollValue = Vector2.zero;
            }

            m_XConstraintValue = m_XConstraintInput.ReadIsPerformed();
            m_YConstraintValue = m_YConstraintInput.ReadIsPerformed();
            m_ZConstraintValue = m_ZConstraintInput.ReadIsPerformed();
            m_ResetValue = m_ResetInput.ReadWasPerformedThisFrame();

            m_Axis2DValue = Vector2.ClampMagnitude(m_Axis2DInput.ReadValue(), 1f);

            if (m_TogglePrimary2DAxisTargetInput.ReadWasPerformedThisFrame())
                axis2DTargets = Axis2DTargets.Primary2DAxis;

            if (m_ToggleSecondary2DAxisTargetInput.ReadWasPerformedThisFrame())
                axis2DTargets = Axis2DTargets.Secondary2DAxis;
#endif
        }

        void InitializeControllerHandActions()
        {
            if (m_QuickActionControllerInputModes.Count > 0)
            {
                m_CurrentState.leftControllerInputMode = m_QuickActionControllerInputModes[0];
                m_CurrentState.rightControllerInputMode = m_QuickActionControllerInputModes[0];
            }

            m_CurrentState.leftHandExpression = m_HandPlaybackManager.restingHandExpression;
            m_CurrentState.rightHandExpression = m_HandPlaybackManager.restingHandExpression;
        }

        void CycleQuickAction()
        {
#if ENABLE_VR || UNITY_GAMECORE
            m_PerformingLeftQuickAction = false;
            m_PerformingRightQuickAction = false;

            if (m_CurrentState.deviceMode == SimulatedDeviceLifecycleManager.DeviceMode.Controller)
            {
                if (m_QuickActionControllerInputModes.Count == 0)
                {
                    Debug.LogWarning("The key to switch between controller inputs has been pressed," +
                        " but there doesn't seem to be any inputs set in the quick-action controller input modes.", this);
                    return;
                }

                if (m_CurrentState.manipulatingLeftController)
                {
                    m_LeftControllerInputModeIndex = (m_LeftControllerInputModeIndex < (m_QuickActionControllerInputModes.Count - 1)) ? (m_LeftControllerInputModeIndex + 1) : 0;
                    m_CurrentState.leftControllerInputMode = m_QuickActionControllerInputModes[m_LeftControllerInputModeIndex];
                }

                if (m_CurrentState.manipulatingRightController)
                {
                    m_RightControllerInputModeIndex = (m_RightControllerInputModeIndex < (m_QuickActionControllerInputModes.Count - 1)) ? (m_RightControllerInputModeIndex + 1) : 0;
                    m_CurrentState.rightControllerInputMode = m_QuickActionControllerInputModes[m_RightControllerInputModeIndex];
                }
            }
            else if (m_CurrentState.deviceMode == SimulatedDeviceLifecycleManager.DeviceMode.Hand)
            {
                CycleQuickActionHandExpression();
            }
#endif
        }

        void PerformQuickAction()
        {
#if ENABLE_VR || UNITY_GAMECORE
            if (m_CurrentState.manipulatingLeftDevice)
                m_PerformingLeftQuickAction = !m_PerformingLeftQuickAction;
            if (m_CurrentState.manipulatingRightDevice)
                m_PerformingRightQuickAction = !m_PerformingRightQuickAction;

            if (m_CurrentState.deviceMode == SimulatedDeviceLifecycleManager.DeviceMode.Controller)
            {
                if (m_CurrentState.manipulatingLeftController)
                    ToggleControllerButtonInput(ref m_LeftControllerState, m_CurrentState.leftControllerInputMode);
                if (m_CurrentState.manipulatingRightController)
                    ToggleControllerButtonInput(ref m_RightControllerState, m_CurrentState.rightControllerInputMode);
            }
            else if (m_CurrentState.deviceMode == SimulatedDeviceLifecycleManager.DeviceMode.Hand)
            {
                ToggleHandExpression(m_CurrentState.manipulatingLeftHand, m_CurrentState.manipulatingRightHand);
            }
#endif
        }

#if ENABLE_VR || UNITY_GAMECORE
        void ToggleControllerButtonInput(ref XRSimulatedControllerState controllerState, ControllerInputMode inputMode)
        {
            switch (inputMode)
            {
                case ControllerInputMode.None:
                    break;
                case ControllerInputMode.Trigger:
                    controllerState.ToggleButton(ControllerButton.TriggerButton);
                    controllerState.trigger = controllerState.HasButton(ControllerButton.TriggerButton) ? m_TriggerAmount : 0f;
                    break;
                case ControllerInputMode.Grip:
                    controllerState.ToggleButton(ControllerButton.GripButton);
                    controllerState.grip = controllerState.HasButton(ControllerButton.GripButton) ? m_GripAmount : 0f;
                    break;
                case ControllerInputMode.PrimaryButton:
                    controllerState.ToggleButton(ControllerButton.PrimaryButton);
                    break;
                case ControllerInputMode.SecondaryButton:
                    controllerState.ToggleButton(ControllerButton.SecondaryButton);
                    break;
                case ControllerInputMode.Menu:
                    controllerState.ToggleButton(ControllerButton.MenuButton);
                    break;
                case ControllerInputMode.Primary2DAxisClick:
                    controllerState.ToggleButton(ControllerButton.Primary2DAxisClick);
                    break;
                case ControllerInputMode.Secondary2DAxisClick:
                    controllerState.ToggleButton(ControllerButton.Secondary2DAxisClick);
                    break;
                case ControllerInputMode.Primary2DAxisTouch:
                    controllerState.ToggleButton(ControllerButton.Primary2DAxisTouch);
                    break;
                case ControllerInputMode.Secondary2DAxisTouch:
                    controllerState.ToggleButton(ControllerButton.Secondary2DAxisTouch);
                    break;
                case ControllerInputMode.PrimaryTouch:
                    controllerState.ToggleButton(ControllerButton.PrimaryTouch);
                    break;
                case ControllerInputMode.SecondaryTouch:
                    controllerState.ToggleButton(ControllerButton.SecondaryTouch);
                    break;
                default:
                    Assert.IsTrue(false, $"Unhandled {nameof(inputMode)}={inputMode}.");
                    break;
            }
        }

        static void ClearControllerButtonInput(ref XRSimulatedControllerState controllerState)
        {
            controllerState.trigger = 0f;
            controllerState.grip = 0f;
            controllerState.buttons = 0;
        }

        void UpdateControllerFreezeState(bool wasManipulating, bool isManipulating,
            ref bool frozen, ref ushort frozenButtons, ref XRSimulatedControllerState controllerState,
            bool pointAndClickGrip, bool pointAndClickTrigger)
        {
            if (wasManipulating && !isManipulating)
            {
                frozen = true;
                frozenButtons = BuildFreezeSnapshot(pointAndClickGrip, pointAndClickTrigger);
            }
            else if (!wasManipulating && isManipulating)
            {
                if (frozen)
                    ClearFrozenButtons(ref controllerState, frozenButtons);
                frozen = false;
            }
        }

        ushort BuildFreezeSnapshot(bool pointAndClickGrip, bool pointAndClickTrigger)
        {
            ushort mask = 0;
            if (m_GripInput.ReadIsPerformed() || pointAndClickGrip)
                mask |= (ushort)(1 << (int)ControllerButton.GripButton);
            if (m_TriggerInput.ReadIsPerformed() || pointAndClickTrigger)
                mask |= (ushort)(1 << (int)ControllerButton.TriggerButton);
            if (m_PrimaryButtonInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.PrimaryButton);
            if (m_SecondaryButtonInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.SecondaryButton);
            if (m_MenuInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.MenuButton);
            if (m_Primary2DAxisClickInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.Primary2DAxisClick);
            if (m_Secondary2DAxisClickInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.Secondary2DAxisClick);
            if (m_Primary2DAxisTouchInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.Primary2DAxisTouch);
            if (m_Secondary2DAxisTouchInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.Secondary2DAxisTouch);
            if (m_PrimaryTouchInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.PrimaryTouch);
            if (m_SecondaryTouchInput.ReadIsPerformed())
                mask |= (ushort)(1 << (int)ControllerButton.SecondaryTouch);
            return mask;
        }

        static void ClearFrozenButtons(ref XRSimulatedControllerState controllerState, ushort frozenButtons)
        {
            controllerState.buttons &= (ushort)~frozenButtons;
            if ((frozenButtons & (1 << (int)ControllerButton.GripButton)) != 0)
                controllerState.grip = 0f;
            if ((frozenButtons & (1 << (int)ControllerButton.TriggerButton)) != 0)
                controllerState.trigger = 0f;
        }

        void ApplyFrozenButtonState(ref XRSimulatedControllerState controllerState, bool isFrozen, ref ushort frozenButtons)
        {
            if (!isFrozen || frozenButtons == 0)
                return;

            if (m_GripInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.GripButton));
            if (m_TriggerInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.TriggerButton));
            if (m_PrimaryButtonInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.PrimaryButton));
            if (m_SecondaryButtonInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.SecondaryButton));
            if (m_MenuInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.MenuButton));
            if (m_Primary2DAxisClickInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.Primary2DAxisClick));
            if (m_Secondary2DAxisClickInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.Secondary2DAxisClick));
            if (m_Primary2DAxisTouchInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.Primary2DAxisTouch));
            if (m_Secondary2DAxisTouchInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.Secondary2DAxisTouch));
            if (m_PrimaryTouchInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.PrimaryTouch));
            if (m_SecondaryTouchInput.ReadWasPerformedThisFrame())
                frozenButtons &= unchecked((ushort)~(1 << (int)ControllerButton.SecondaryTouch));

            controllerState.buttons |= frozenButtons;

            if ((frozenButtons & (1 << (int)ControllerButton.GripButton)) != 0)
                controllerState.grip = m_GripAmount;
            if ((frozenButtons & (1 << (int)ControllerButton.TriggerButton)) != 0)
                controllerState.trigger = m_TriggerAmount;
        }

        void SetTrackedStates()
        {
            m_LeftControllerState.isTracked = m_LeftControllerIsTracked;
            m_RightControllerState.isTracked = m_RightControllerIsTracked;
            m_LeftHandState.isTracked = m_LeftHandIsTracked;
            m_RightHandState.isTracked = m_RightHandIsTracked;
            m_HMDState.isTracked = m_HMDIsTracked;
            m_LeftControllerState.trackingState = (int)m_LeftControllerTrackingState;
            m_RightControllerState.trackingState = (int)m_RightControllerTrackingState;
            m_HMDState.trackingState = (int)m_HMDTrackingState;
        }
#endif

        void CycleTargetDevices()
        {
            if (m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.HMD))
                m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithoutDevice(TargetedDevices.HMD);

            if (m_CurrentState.targetedDeviceInput == TargetedDevices.None)
                m_CurrentState.targetedDeviceInput = TargetedDevices.FPS | TargetedDevices.RightDevice;
            else if (m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.FPS))
            {
                m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithoutDevice(TargetedDevices.FPS);

                if (!m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.LeftDevice) && !m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.RightDevice))
                    m_CurrentState.targetedDeviceInput = TargetedDevices.LeftDevice | TargetedDevices.RightDevice;
            }
            else if (m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.LeftDevice) || m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.RightDevice))
                m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithDevice(TargetedDevices.FPS);
        }

        void HandleLeftOrRightDeviceToggle()
        {
            if (m_ToggleManipulateWaitingForReleaseBoth)
            {
                m_ToggleManipulateWaitingForReleaseBoth = m_ToggleManipulateLeftInput.ReadIsPerformed() || m_ToggleManipulateRightInput.ReadIsPerformed();
                return;
            }

            // If both buttons are pressed simultaneously, activate both devices.
            // We don't wait until release in that case in order to have immediate feedback that the gesture was accepted.
            // Waiting until button release for individual presses makes it easier to avoid unintended changes
            // when the user wants to activate the simultaneous gesture.
            if (m_ToggleManipulateLeftInput.ReadIsPerformed() && m_ToggleManipulateRightInput.ReadIsPerformed())
            {
                if (m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.HMD))
                    m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithoutDevice(TargetedDevices.HMD);

                // Once both are pressed simultaneously,
                // prevent further toggling until both buttons are released.
                m_ToggleManipulateWaitingForReleaseBoth = true;

                if (m_CurrentState.targetedDeviceInput == (TargetedDevices.LeftDevice | TargetedDevices.RightDevice))
                    m_DeviceLifecycleManager.SwitchDeviceMode();
                else
                    m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithDevice(TargetedDevices.LeftDevice).WithDevice(TargetedDevices.RightDevice)
                        .WithoutDevice(TargetedDevices.FPS);
            }
            else if (m_ToggleManipulateLeftInput.ReadWasCompletedThisFrame())
            {
                if (m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.HMD))
                    m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithoutDevice(TargetedDevices.HMD);

                if (m_CurrentState.targetedDeviceInput == TargetedDevices.LeftDevice)
                    m_DeviceLifecycleManager.SwitchDeviceMode();
                else
                    m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithDevice(TargetedDevices.LeftDevice)
                        .WithoutDevice(TargetedDevices.RightDevice).WithoutDevice(TargetedDevices.FPS);
            }
            else if (m_ToggleManipulateRightInput.ReadWasCompletedThisFrame())
            {
                if (m_CurrentState.targetedDeviceInput.HasDevice(TargetedDevices.HMD))
                    m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithoutDevice(TargetedDevices.HMD);

                if (m_CurrentState.targetedDeviceInput == TargetedDevices.RightDevice)
                    m_DeviceLifecycleManager.SwitchDeviceMode();
                else
                    m_CurrentState.targetedDeviceInput = m_CurrentState.targetedDeviceInput.WithDevice(TargetedDevices.RightDevice)
                        .WithoutDevice(TargetedDevices.LeftDevice).WithoutDevice(TargetedDevices.FPS);
            }
        }

        void HandleHMDToggle()
        {
            if (m_CurrentState.targetedDeviceInput != TargetedDevices.HMD)
            {
                m_PreviousTargetedDevices = m_CurrentState.targetedDeviceInput;
                m_CurrentState.targetedDeviceInput = TargetedDevices.HMD;
            }
            else
            {
                m_CurrentState.targetedDeviceInput = m_PreviousTargetedDevices;
            }
        }

        void CycleQuickActionHandExpression()
        {
#if XR_HANDS_1_8_OR_NEWER
            if (m_DeviceLifecycleManager == null)
                return;

            var handExpressions = m_HandPlaybackManager.simulatedHandExpressions;

            if (m_CurrentState.manipulatingLeftHand)
            {
                int index = (m_CurrentState.leftHandExpression == m_HandPlaybackManager.restingHandExpression) ? -1 : m_LeftHandExpressionIndex;
                for (var i = 0; i < handExpressions.Count; ++i)
                {
                    index = (index < (handExpressions.Count - 1)) ? (index + 1) : 0;
                    if (handExpressions[index].isQuickAction)
                    {
                        m_LeftHandExpressionIndex = index;
                        m_CurrentState.leftHandExpression = handExpressions[index];
                        m_LeftHandHotkeyToggled = false;
                        m_HandPlaybackManager.ToggleHandPlayback(m_CurrentState.leftHandExpression, false, Handedness.Left);
                        break;
                    }
                }
            }

            if (m_CurrentState.manipulatingRightHand)
            {
                int index = (m_CurrentState.rightHandExpression == m_HandPlaybackManager.restingHandExpression) ? -1 : m_RightHandExpressionIndex;
                for (var i = 0; i < handExpressions.Count; ++i)
                {
                    index = (index < (handExpressions.Count - 1)) ? (index + 1) : 0;
                    if (handExpressions[index].isQuickAction)
                    {
                        m_RightHandExpressionIndex = index;
                        m_CurrentState.rightHandExpression = handExpressions[index];
                        m_RightHandHotkeyToggled = false;
                        m_HandPlaybackManager.ToggleHandPlayback(m_CurrentState.rightHandExpression, false, Handedness.Right);
                        break;
                    }
                }
            }
#endif
        }

#if XR_HANDS_1_1_OR_NEWER
        void OnDeviceModeChanged(SimulatedDeviceLifecycleManager.DeviceMode mode)
        {
            m_PerformingLeftQuickAction = false;
            m_PerformingRightQuickAction = false;

            if (m_DeviceLifecycleManager == null || m_DeviceLifecycleManager.handSubsystem == null || m_HandPlaybackManager.restingHandExpression == null)
                return;

            if (mode == SimulatedDeviceLifecycleManager.DeviceMode.Hand)
            {
#if ENABLE_VR || UNITY_GAMECORE
                ClearControllerButtonInput(ref m_LeftControllerState);
                ClearControllerButtonInput(ref m_RightControllerState);
                m_LeftControllerButtonsFrozen = false;
                m_RightControllerButtonsFrozen = false;
                m_LeftControllerFrozenButtons = 0;
                m_RightControllerFrozenButtons = 0;
#endif
#if XR_HANDS_1_8_OR_NEWER
                if (m_HandPlaybackManager.restingHandExpression.captureSequence != null)
                {
                    m_HandPlaybackManager.ToggleHandPlayback(m_HandPlaybackManager.restingHandExpression, false, Handedness.Left);
                    m_HandPlaybackManager.ToggleHandPlayback(m_HandPlaybackManager.restingHandExpression, false, Handedness.Right);
                    m_CurrentState.leftHandExpression = m_HandPlaybackManager.restingHandExpression;
                    m_CurrentState.rightHandExpression = m_HandPlaybackManager.restingHandExpression;
                }
#endif
            }
            else
            {
#if XR_HANDS_1_8_OR_NEWER
                var playbackLeft = m_DeviceLifecycleManager.leftHandPlayback;
                if (playbackLeft != null)
                    playbackLeft.sourceCaptureSequence = null;

                var playbackRight = m_DeviceLifecycleManager.rightHandPlayback;
                if (playbackRight != null)
                    playbackRight.sourceCaptureSequence = null;
#endif
            }
        }
#endif

        /// <summary>
        /// Checks whether rotation input is currently being performed from keyboard or mouse.
        /// </summary>
        /// <returns>Returns <see langword="true"/> if rotation input is currently being performed.</returns>
        internal bool RotationInputIsPerformed() => m_ToggleMouseInput.ReadIsPerformed() || m_RotationDeltaValue != Vector2.zero;

        void HandlePointAndClickSelect(HitType hitType)
        {
#if ENABLE_VR || UNITY_GAMECORE
            // Set controller's input. Default to grip, but do trigger if world-space UI hit.
            // We also do grip when hitting nothing since it's still possible the interactor is hitting an interactable
            // object since sphere/cone casting may have hit something that the ray cast done by this simulator did not.
            // Users should be able to at least try selecting the object, especially when there is a valid hover.
            // Do nothing if hitting screen-space UI.
            if (hitType == HitType.Object || hitType == HitType.None)
            {
                if (m_CurrentState.manipulatingLeftController)
                {
                    m_LeftControllerState.grip = m_GripAmount;
                    m_LeftControllerState.WithButton(ControllerButton.GripButton);
                    m_PerformingLeftPointAndClickGripInteraction = true;
                }

                if (m_CurrentState.manipulatingRightController)
                {
                    m_RightControllerState.grip = m_GripAmount;
                    m_RightControllerState.WithButton(ControllerButton.GripButton);
                    m_PerformingRightPointAndClickGripInteraction = true;
                }
            }
            else if (hitType == HitType.WorldUI)
            {
                if (m_CurrentState.manipulatingLeftController)
                {
                    m_LeftControllerState.trigger = m_TriggerAmount;
                    m_LeftControllerState.WithButton(ControllerButton.TriggerButton);
                    m_PerformingLeftPointAndClickTriggerInteraction = true;
                }

                if (m_CurrentState.manipulatingRightController)
                {
                    m_RightControllerState.trigger = m_TriggerAmount;
                    m_RightControllerState.WithButton(ControllerButton.TriggerButton);
                    m_PerformingRightPointAndClickTriggerInteraction = true;
                }
            }
#endif
        }

        void HandlePointAndClickSelectHand()
        {
#if XR_HANDS_1_8_OR_NEWER
           if (m_PointAndClickHandExpression == null || m_PointAndClickHandExpression.captureSequence == null)
                 return;

            if (m_CurrentState.manipulatingLeftHand)
            {
                // If the previous capture sequence is different from the point-and-click capture sequence,
                // then ToggleHandPlayback() needs to be called twice to play the clip from start to end.
                if (m_DeviceLifecycleManager.leftHandPlayback.sourceCaptureSequence != m_PointAndClickHandExpression.captureSequence)
                    m_HandPlaybackManager.ToggleHandPlayback(m_PointAndClickHandExpression, true, Handedness.Left);

                m_HandPlaybackManager.ToggleHandPlayback(m_PointAndClickHandExpression, true, Handedness.Left);
            }

            if (m_CurrentState.manipulatingRightHand)
            {
                if (m_DeviceLifecycleManager.rightHandPlayback.sourceCaptureSequence != m_PointAndClickHandExpression.captureSequence)
                    m_HandPlaybackManager.ToggleHandPlayback(m_PointAndClickHandExpression, true, Handedness.Right);

                m_HandPlaybackManager.ToggleHandPlayback(m_PointAndClickHandExpression, true, Handedness.Right);
            }
#endif
        }

        void ClearPointAndClickSelect()
        {
#if ENABLE_VR || UNITY_GAMECORE
            if (m_PerformingLeftPointAndClickGripInteraction && !m_LeftControllerButtonsFrozen)
            {
                m_LeftControllerState.grip = 0f;
                m_LeftControllerState.WithButton(ControllerButton.GripButton, false);
                m_PerformingLeftPointAndClickGripInteraction = false;
                if (m_CurrentState.leftControllerInputMode == ControllerInputMode.Grip)
                    m_PerformingLeftQuickAction = false;
            }

            if (m_PerformingLeftPointAndClickTriggerInteraction && !m_LeftControllerButtonsFrozen)
            {
                m_LeftControllerState.trigger = 0f;
                m_LeftControllerState.WithButton(ControllerButton.TriggerButton, false);
                m_PerformingLeftPointAndClickTriggerInteraction = false;
                if (m_CurrentState.leftControllerInputMode == ControllerInputMode.Trigger)
                    m_PerformingLeftQuickAction = false;
            }

            if (m_PerformingRightPointAndClickGripInteraction && !m_RightControllerButtonsFrozen)
            {
                m_RightControllerState.grip = 0f;
                m_RightControllerState.WithButton(ControllerButton.GripButton, false);
                m_PerformingRightPointAndClickGripInteraction = false;
                if (m_CurrentState.rightControllerInputMode == ControllerInputMode.Grip)
                    m_PerformingRightQuickAction = false;
            }

            if (m_PerformingRightPointAndClickTriggerInteraction && !m_RightControllerButtonsFrozen)
            {
                m_RightControllerState.trigger = 0f;
                m_RightControllerState.WithButton(ControllerButton.TriggerButton, false);
                m_PerformingRightPointAndClickTriggerInteraction = false;
                if (m_CurrentState.rightControllerInputMode == ControllerInputMode.Trigger)
                    m_PerformingRightQuickAction = false;
            }

            if (m_CurrentState.deviceMode == SimulatedDeviceLifecycleManager.DeviceMode.Hand)
            {
                if (m_CurrentState.manipulatingLeftHand)
                    m_PerformingLeftQuickAction = false;
                if (m_CurrentState.manipulatingRightHand)
                    m_PerformingRightQuickAction = false;
            }
#endif
        }

        bool TryGetClosestRaycastHitPoint(Vector2 screenPosition, Vector3 origin, Vector3 direction, out Vector3 hitPosition, out HitType hitType)
        {
            //CONSIDER: #XRA-663
            var raycastHitCount = m_LocalPhysicsScene.Raycast(origin, direction, m_RaycastHits);
            var uiRaycastResult = (m_UIInputModule != null || FindUIInputModule()) ? m_UIInputModule.PerformRaycast(ref m_UIPointerEventData, screenPosition) : default;

            if (raycastHitCount > 0)
            {
                SortingHelpers.SortRaycastHitsByDistance(m_RaycastHits, raycastHitCount);

                for (var i = 0; i < raycastHitCount; i++)
                {
                    var raycastHit = m_RaycastHits[i];

                    if (m_DeviceAimRaycastFilter.DiscardRaycastHit(raycastHit))
                        continue;

                    if (!uiRaycastResult.isValid || (raycastHit.distance < uiRaycastResult.distance))
                    {
                        hitPosition = raycastHit.point;
                        hitType = HitType.Object;
                        m_PreviousRaycastHitDistance = raycastHit.distance;
                        return true;
                    }

                    break;
                }
            }

            if (uiRaycastResult.isValid)
            {
                // Only aim at world space UI, not screen space UI.
                hitPosition = uiRaycastResult.worldPosition;
                if (uiRaycastResult.distance > 0f && !IsScreenSpaceCanvas(uiRaycastResult.gameObject))
                {
                    hitType = HitType.WorldUI;
                    m_PreviousRaycastHitDistance = uiRaycastResult.distance;
                    return true;
                }

                hitType = HitType.ScreenUI;
                return false;
            }

            hitPosition = default;
            hitType = HitType.None;
            return false;
        }

        static bool IsScreenSpaceCanvas(GameObject hitObject)
        {
            if (hitObject == null)
                return false;

            var canvas = hitObject.GetComponentInParent<Canvas>();
            return canvas != null && canvas.renderMode != RenderMode.WorldSpace;
        }

        bool FindUIInputModule()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem != null && eventSystem.currentInputModule != null)
            {
                m_UIInputModule = eventSystem.currentInputModule as XRUIInputModule;
            }
            return m_UIInputModule != null;
        }

        void DisableInputModuleInput()
        {
            if (m_UIInputModule != null || FindUIInputModule())
            {
                if (!m_InputModuleChangeLogged)
                {
                    Debug.Log("To avoid interfering with point and click interactions, XRUIInputModule pointer input will be limited to screen space UI while the simulated devices are active.", this);
                    m_InputModuleChangeLogged = true;
                }

                m_UIInputModule.blockWorldSpacePointerInput = true;
            }
        }

        void RestoreInputModuleInput()
        {
            if (m_UIInputModule != null || FindUIInputModule())
            {
                m_UIInputModule.blockWorldSpacePointerInput = false;
            }
        }

        void HandlePointAndClickActive()
        {
            bool canUsePointAndClick = ((m_CanUsePointAndClickControllers && m_CurrentState.deviceMode == SimulatedDeviceLifecycleManager.DeviceMode.Controller)
                || (m_CanUsePointAndClickHands && m_CurrentState.deviceMode == SimulatedDeviceLifecycleManager.DeviceMode.Hand));

            if (canUsePointAndClick)
            {
                var manipulatingDevice = m_CurrentState.manipulatingLeftDevice || m_CurrentState.manipulatingRightDevice;
                if (m_UsePointAndClick && !m_PointAndClickActive && manipulatingDevice)
                {
                    m_PointAndClickActive = true;
                    DisableInputModuleInput();
                }
                else if (m_PointAndClickActive && (m_CurrentState.manipulatingHMD || !m_UsePointAndClick))
                {
                    m_PointAndClickActive = false;
                    RestoreInputModuleInput();
                }
            }
            else if (m_PointAndClickActive)
            {
                m_PointAndClickActive = false;
                RestoreInputModuleInput();
            }

            //This check covers the case in which the UIInputModule was not available in the first call in this method due to the execution order.
            if (m_PointAndClickActive)
                DisableInputModuleInput();
        }

        void ProcessPointAndClick()
        {
#if ENABLE_VR || UNITY_GAMECORE
            if (m_PointAndClickActive && !RotationInputIsPerformed())
            {
                if (!XRSimulatorUtility.FindCameraTransform(ref m_CachedCamera, ref m_CameraTransform))
                    return;

                Vector2 screenPosition = m_MousePointInput.ReadValue();
                m_ScreenToWorldPoint = m_CachedCamera.camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, m_CachedCamera.camera.nearClipPlane));
                m_RaycastDirVector = (m_ScreenToWorldPoint - m_CameraTransform.position).normalized;

                if (TryGetClosestRaycastHitPoint(screenPosition, m_ScreenToWorldPoint, m_RaycastDirVector, out var hitPosition, out var hitType))
                {
                    m_HitEndPoint = hitPosition;
                    ProcessAimDeviceAtWorldPoint(m_HitEndPoint);
                }
                else
                {
                    // If we don't have a previous hit distance, use a default distance instead. This prevents the controllers from locking up
                    // when there is no previous hit (e.g. when starting point-and-click in empty space).
                    float distance = m_PreviousRaycastHitDistance > 0f ? m_PreviousRaycastHitDistance : k_DefaultRaycastDistance;
                    Ray screenPointToRay = m_CachedCamera.camera.ScreenPointToRay(screenPosition);
                    Vector3 cachedDistancePoint = screenPointToRay.GetPoint(distance);
                    ProcessAimDeviceAtWorldPoint(cachedDistancePoint);
                }

                if (m_MouseClickInput.ReadWasPerformedThisFrame())
                {
                    HandlePointAndClickSelect(hitType);
#if XR_HANDS_1_8_OR_NEWER
                    HandlePointAndClickSelectHand();
#endif
                }

                var hasUnfrozenLeftInteraction = !m_LeftControllerButtonsFrozen &&
                    (m_PerformingLeftPointAndClickGripInteraction || m_PerformingLeftPointAndClickTriggerInteraction);
                var hasUnfrozenRightInteraction = !m_RightControllerButtonsFrozen &&
                    (m_PerformingRightPointAndClickGripInteraction || m_PerformingRightPointAndClickTriggerInteraction);

                if (m_MouseClickInput.ReadWasCompletedThisFrame() ||
                    (!m_MouseClickInput.ReadIsPerformed() && (hasUnfrozenLeftInteraction || hasUnfrozenRightInteraction)))
                {
                    ClearPointAndClickSelect();
                }
            }
#endif
        }

#if ENABLE_VR || UNITY_GAMECORE
        void ProcessAimDeviceAtWorldPoint(Vector3 endPoint)
        {
            if (m_CurrentState.manipulatingLeftController && m_LeftControllerTransform != null)
                AimDeviceAtWorldPoint(endPoint, m_LeftControllerTransform, ref m_LeftControllerState);

            if (m_CurrentState.manipulatingRightController && m_RightControllerTransform != null)
                AimDeviceAtWorldPoint(endPoint, m_RightControllerTransform, ref m_RightControllerState);

            if (m_CurrentState.manipulatingLeftHand && m_LeftHandAimTransform != null)
            {
                AimDeviceAtWorldPoint(endPoint, m_LeftHandAimTransform, ref m_LeftHandState);
                m_LeftHandAimTransform.rotation = Quaternion.LookRotation((endPoint - m_LeftHandAimTransform.transform.position).normalized);
            }

            if (m_CurrentState.manipulatingRightHand && m_RightHandAimTransform != null)
            {
                AimDeviceAtWorldPoint(endPoint, m_RightHandAimTransform, ref m_RightHandState);
                m_RightHandAimTransform.rotation = Quaternion.LookRotation((endPoint - m_RightHandAimTransform.transform.position).normalized);
            }
        }

        static void AimDeviceAtWorldPoint(Vector3 point, Transform referenceTransform, ref XRSimulatedControllerState controllerState)
        {
            if (referenceTransform.parent == null)
            {
                Debug.LogWarning("Skipping point-and-click device aiming because an XR Origin with a camera does not seem to be configured in the scene.", referenceTransform);
                return;
            }

            var localHitPoint = referenceTransform.parent.InverseTransformPoint(point);
            var controllerDirVector = (localHitPoint - controllerState.devicePosition).normalized;
            controllerState.deviceRotation = Quaternion.LookRotation(controllerDirVector);
        }

        static void AimDeviceAtWorldPoint(Vector3 point, Transform referenceTransform, ref XRSimulatedHandState handState)
        {
            if (referenceTransform.parent == null)
            {
                Debug.LogWarning("Skipping point-and-click device aiming because an XR Origin with a camera does not seem to be configured in the scene.", referenceTransform);
                return;
            }

            var localHitPoint = referenceTransform.parent.InverseTransformPoint(point);
            var handDirVector = (localHitPoint - handState.position).normalized;
            handState.rotation = Quaternion.LookRotation(handDirVector);
        }
#endif

        bool FindLeftRightControllers()
        {
            if (m_InputModalityManager != null)
            {
                if (m_LeftControllerTransform == null && m_InputModalityManager.leftController != null)
                {
                    var trackedPoseDriver = m_InputModalityManager.leftController.transform.GetComponentInChildren<TrackedPoseDriver>();
                    if (trackedPoseDriver != null)
                        m_LeftControllerTransform = trackedPoseDriver.transform;
                }

                if (m_RightControllerTransform == null && m_InputModalityManager.rightController != null)
                {
                    var trackedPoseDriver = m_InputModalityManager.rightController.transform.GetComponentInChildren<TrackedPoseDriver>();
                    if (trackedPoseDriver != null)
                        m_RightControllerTransform = trackedPoseDriver.transform;
                }
            }

            if (m_LeftControllerTransform == null)
                m_LeftControllerTransform = m_CameraTransform;

            if (m_RightControllerTransform == null)
                m_RightControllerTransform = m_CameraTransform;

            return (m_LeftControllerTransform != null || m_RightControllerTransform != null);
        }

        bool FindLeftRightHands()
        {
            if (m_InputModalityManager != null)
            {
                if (m_LeftHandAimTransform == null && m_InputModalityManager.leftHand != null)
                {
                    foreach (var interactor in m_InputModalityManager.leftHand.GetComponentsInChildren<NearFarInteractor>())
                    {
                        var farCaster = interactor.farInteractionCaster;
                        if (farCaster != null && farCaster.castOrigin != null)
                        {
                            m_LeftHandAimTransform = farCaster.castOrigin.transform;
                            break;
                        }
                    }
                }

                if (m_RightHandAimTransform == null && m_InputModalityManager.rightHand != null)
                {
                    foreach (var interactor in m_InputModalityManager.rightHand.GetComponentsInChildren<NearFarInteractor>())
                    {
                        var farCaster = interactor.farInteractionCaster;
                        if (farCaster != null && farCaster.castOrigin != null)
                        {
                            m_RightHandAimTransform = farCaster.castOrigin.transform;
                            break;
                        }
                    }
                }
            }

            if (m_LeftHandAimTransform == null)
                m_LeftHandAimTransform = m_CameraTransform;

            if (m_RightHandAimTransform == null)
                m_RightHandAimTransform = m_CameraTransform;

            return (m_LeftHandAimTransform != null || m_RightHandAimTransform != null);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStaticsOnLoad()
        {
            instance = null;
        }
    }
}
