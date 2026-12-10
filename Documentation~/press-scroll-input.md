---
uid: xri-press-scroll-input
---
# Press Scroll Input

Takes a directional press, such as a hand tracking microgesture swipe or a button press, and outputs a single scroll of a fixed distance. Any component that reads a `Vector2` input can use it.

Holding a press outputs one scroll. To scroll again, release it and press again.

To scroll UI with an interactor, refer to [Scroll UI with XR input](xref:xri-ui-scrolling#scroll-with-single-presses-and-microgestures).

![PressScrollInput component](images/press-scroll-input-reader.png)<br/>*The Press Scroll Input showing all properties.*

## Press Scroll Input properties

The Press Scroll Input contains the following properties:

| **Property** | **Description** |
| :--- | :--- |
| **Scroll Input** | The direction to scroll in, such as a **2D Vector** composite of microgesture swipes or buttons. Only the direction is used. |
| **Scroll Amount** | The distance each press scrolls, in pixels, on a scroll view with default settings. Refer to [Scroll distance](xref:xri-ui-scrolling#scroll-distance) to scale it per scroll view. |

## Bind Scroll Input

**Scroll Input** reads a direction (`Vector2`).

* **Microgestures**: bind to the `microgestureSwipe` control of `<XRHandDevice>`, such as `<XRHandDevice>{LeftHand}/microgestureSwipe` or `<XRHandDevice>{RightHand}/microgestureSwipe`. Add an **Invert Vector 2** processor with **Invert Y** disabled, so horizontal swipes scroll the same direction as the thumbstick. The **Microgesture Scroll** actions in the Starter Assets sample are set up this way, one for each hand.
* **Buttons or a D-pad**: bind them to a **2D Vector** composite. Only bind the directions you need, such as **Up** and **Down** for two face buttons.
* **Thumbstick**: add a **Stick Deadzone** processor to the binding. Without it, the stick rarely returns exactly to zero, so the next push doesn't count as a new press. Return the stick to center between scrolls.

> [!NOTE]
> Microgestures require OpenXR Plugin 7.0.0-pre.1 or newer. The microgesture actions in the Starter Assets `XRI Default Input Actions` asset bind to `<XRHandDevice>` controls, which require XR Hands 7.0.0-pre.1 or newer.

## Additional resources

* [Scroll UI with XR input](xref:xri-ui-scrolling)
* [`PressScrollInput` class](xref:UnityEngine.XR.Interaction.Toolkit.Inputs.PressScrollInput)
* [Input readers](xref:xri-input-readers)
* [Component index](xref:xri-components)
