---
uid: xri-whats-new-7-0
---
# What's new in version 7.0

XR Interaction Toolkit 7.0 aligns the package version with Unity 7, adds gaze aim and hand tracking microgesture support, and makes the remaining deprecated APIs obsolete, including the XR Controller components, the legacy locomotion components, the AR gesture components, and the XR Device Simulator.

Discover new features and performance improvements in the latest update to the XR Interaction Toolkit. For a full list of changes and updates in this version, refer to the [XR Interaction Toolkit package changelog](xref:xri-changelog).

## Added

### Gaze aim

Gaze aim lets users target objects and UI by looking at them, then select with their hand or controller, such as with a pinch or a controller button. They can also scroll the UI they look at with microgesture swipes. Their hands can rest in their lap, and they don't need to aim a ray. It suits UI and far objects, and works alongside near interaction such as direct poking and grabbing.

Gaze aim is available in the [Hands Interaction Demo](xref:xri-samples-hands-interaction-demo) sample and is off by default. Refer to [Gaze aim](xref:xri-samples-hands-interaction-demo#gaze-aim) for how to turn it on and set up eye tracking.

### Microgesture support

You can now scroll UI and move around with hand tracking microgestures, such as thumb taps and swipes:

* **UI scrolling**: swipe to scroll the UI you point at. The new [Press Scroll Input](xref:xri-press-scroll-input) component and the **UI Scroll Momentum** interactor option make each swipe scroll a fixed distance and glide to a stop. Refer to [Scroll UI with XR input](xref:xri-ui-scrolling).
* **Locomotion**: tap to enter teleport mode, swipe to snap turn or step, and tap again to teleport. Stepping uses the new [Step Move Provider](xref:xri-step-move-provider). Refer to [Step movement](xref:xri-step-movement).

The [Hands Interaction Demo](xref:xri-samples-hands-interaction-demo) sample is set up for both. Refer to [Microgesture UI scrolling](xref:xri-samples-hands-interaction-demo#microgesture-ui-scrolling) and [Microgesture locomotion](xref:xri-samples-hands-interaction-demo#microgesture-locomotion) for how to use them.

### XR UI Toolkit Manager: PanelRenderer support

The XR UI Toolkit Manager now supports `PanelRenderer` panels in addition to `UIDocument` for world-space UI Toolkit interaction. Poke and ray interactions work with both panel types. A new `panelComponent` property on [`UIHoverEventArgs`](xref:UnityEngine.XR.Interaction.Toolkit.UI.UIHoverEventArgs) provides access to the panel host component during hover events. Refer to [UI Toolkit support](xref:xri-ui-world-space-ui-toolkit-support).

## Changed

### Package version alignment

The package version changed from 3.7 to 7.0 to align the package major version with Unity 7. The minimum supported Unity Editor version increased to 7000.0 from 6000.0, and the minimum uGUI version increased to 7.0.0 from 2.0.0.

### Recommended XR Hands version

The recommended version of the [XR Hands](https://docs.unity3d.com/Manual/com.unity.xr.hands.html) package is now 7.0.0-pre.1 or newer, which drives the aim pose input controls of `<XRHandDevice>` from Meta Hand Tracking Aim. The `XRI Default Input Actions` asset in the Starter Assets sample no longer binds the hand aim actions to `<MetaAimHand>`.

## Breaking changes

XR Interaction Toolkit 7.0 contains breaking changes:

* Interactors read input only from their input reader properties, not from an XR Controller component.
* The Continuous Move Provider, Grab Move Provider, and Two-Handed Grab Move Provider components no longer apply gravity themselves. To apply gravity during locomotion, add a Gravity Provider component.
* Locomotion providers require a Locomotion Mediator component, and no longer fall back to the obsolete Locomotion System component.
* The AR gesture recognizers no longer support Input Manager touch input.
* APIs marked obsolete in earlier versions now cause compiler errors instead of warnings.

To upgrade your project, refer to [Upgrade to XR Interaction Toolkit 7.0](xref:xri-upgrade-guide-7-0).

## Removed

The following features have been removed:

* The XR Device Simulator sample. Use the [XR Interaction Simulator](xref:xri-samples-xr-interaction-simulator) sample instead.
* The **Use Classic XR Device Simulator** setting from the XR Interaction Simulator project settings.
* Obsolete APIs that previously reported a compiler error, including `XRRig`, `XRLegacyGrabTransformer`, `XRInteractableEvent`, and `XRInteractorEvent`. For the full list, refer to the [XR Interaction Toolkit package changelog](xref:xri-changelog).
