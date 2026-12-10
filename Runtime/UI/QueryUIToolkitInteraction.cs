using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace UnityEngine.XR.Interaction.Toolkit.UI
{
    /// <summary>
    /// Sets whether physics queries hit Trigger colliders and include or ignore UI Toolkit panel (UIDocument or PanelRenderer) trigger colliders.
    /// </summary>
    /// <seealso cref="XRPokeInteractor.uiToolkitTriggerInteraction"/>
    /// <seealso cref="CurveInteractionCaster.raycastUIToolkitTriggerInteraction"/>
    /// <seealso cref="XRRayInteractor.raycastUIToolkitTriggerInteraction"/>
    public enum QueryUIToolkitInteraction
    {
        /// <summary>
        /// Queries never report Trigger hits that are associated with a UI Toolkit panel.
        /// </summary>
        Ignore,

        /// <summary>
        /// Queries always report Trigger hits that are associated with a UI Toolkit panel.
        /// </summary>
        Collide,
    }
}
