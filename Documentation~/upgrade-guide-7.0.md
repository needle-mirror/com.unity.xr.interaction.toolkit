---
uid: xri-upgrade-guide-7-0
---
# Upgrade to XR Interaction Toolkit 7.0

Upgrade your project to XR Interaction Toolkit 7.0.

XR Interaction Toolkit 7.0 contains breaking changes that require action to successfully upgrade your project when you [upgrade the package](xref:um-upm-ui-update) from previous versions.

The following sections outline the changes you need to make to your project to use XR Interaction Toolkit 7.0.

## Interactors read input only from input readers

Interactors now always read input from their input reader properties, such as `selectInput` and `activateInput`. Interactors no longer read input from an XR Controller component.

The **Inspector** window for interactors no longer shows the **Audio Events**, **Haptic Events**, or **XR Controller Configuration** sections, and interactors no longer convert these settings to feedback components at runtime. To play audio or haptics when interaction events occur, add the [Simple Audio Feedback](xref:xri-simple-audio-feedback) and [Simple Haptic Feedback](xref:xri-simple-haptic-feedback) components.

## Gravity requires a Gravity Provider component

The Continuous Move Provider, Grab Move Provider, and Two-Handed Grab Move Provider components no longer apply gravity themselves, and their **Use Gravity** and **Gravity Application Mode** settings are removed. To apply gravity during locomotion, add a [Gravity Provider](xref:gravity-provider) component to your XR Origin.

## Locomotion providers require a Locomotion Mediator component

Locomotion providers no longer fall back to the obsolete Locomotion System component. Each locomotion provider requires a Locomotion Mediator component. If a locomotion provider can't find a Locomotion Mediator component in the scene, it logs an error and disables itself. For more information, refer to [Locomotion overview](xref:xri-locomotion).

## AR gestures use Enhanced Touch input only

The AR gesture recognizers create gestures only from Input System Enhanced Touch input. Input Manager touch input is no longer supported.

If the **Active Input Handling** setting in **Edit** > **Project Settings** > **Player** is **Input Manager (Old)** or **Both**, the AR gesture recognizers don't create gestures. To use AR gestures, set **Active Input Handling** to **Input System Package (New)**. If your project uses **Both**, you can instead add `XRI_LEGACY_INPUT_DISABLED` to your project's scripting define symbols.

## Obsolete APIs cause compiler errors

All obsolete APIs that previously reported a compiler warning now report a compiler error, and their implementations have been removed. Where an obsolete API is still used, for example from a precompiled assembly, properties return default values and methods throw a `NotSupportedException`. The affordance system and its related APIs are unchanged.

The following table lists the main obsolete components and APIs and their replacements.

| Obsolete components and APIs | Replacement |
| :--------------------------- | :---------- |
| XR Controller (Action-based), XR Controller (Device-based), `XRBaseController`, XR Screen Space Controller, and `XRBaseControllerInteractor` | Input reader properties on interactors. Refer to the [XRI 3.0 upgrade guide](xref:xri-upgrade-guide-3-0). |
| Locomotion System, Character Controller Driver, and the Action-based and Device-based Continuous Move, Continuous Turn, and Snap Turn Providers | `LocomotionMediator` and the Continuous Move, Continuous Turn, and Snap Turn Providers. Refer to [Locomotion overview](xref:xri-locomotion). |
| AR Gesture Interactor, the AR interactables, `ARBaseGestureInteractable`, and `GestureTransformationUtility` | Cross-platform AR components. Refer to [AR interaction](xref:xri-ar-interaction). |
| XR Device Simulator, `XRDeviceSimulatorLoader`, `SimulatedHandExpressionManager`, `HandExpressionCapture`, `HandExpressionDataExtractor`, and `SimulatedHandExpression.icon` | [XR Interaction Simulator](xref:xri-xr-interaction-simulator-overview) |
| `InputHelpers` | `XRInputDeviceButtonReader` or `XRInputDeviceValueReader`. Refer to [Input readers](xref:xri-input-readers). |

## Additional resources

* [What's new in version 7.0](xref:xri-whats-new-7-0)
* [XR Interaction Toolkit package changelog](xref:xri-changelog)
* [XRI 3.0 upgrade guide](xref:xri-upgrade-guide-3-0)
* [Switch to another version of a UPM package](xref:um-upm-ui-update) (Unity Manual)
