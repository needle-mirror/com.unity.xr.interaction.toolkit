using System;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace UnityEngine.XR.Interaction.Toolkit.UI
{
    /// <summary>
    /// (Deprecated) Sets whether physics queries hit Trigger colliders and include or ignore UI Toolkit panel (UIDocument or PanelRenderer) trigger colliders.
    /// </summary>
    /// <remarks>
    /// <c>QueryUIDocumentInteraction</c> has been deprecated. Use <see cref="QueryUIToolkitInteraction"/> instead.
    /// </remarks>
    /// <seealso cref="XRPokeInteractor.uiDocumentTriggerInteraction"/>
    /// <seealso cref="CurveInteractionCaster.raycastUIDocumentTriggerInteraction"/>
    /// <seealso cref="XRRayInteractor.raycastUIDocumentTriggerInteraction"/>
    [Obsolete("QueryUIDocumentInteraction has been deprecated in version 7.0.0. Use QueryUIToolkitInteraction instead.")]
    public enum QueryUIDocumentInteraction
    {
        // Values must match QueryUIToolkitInteraction since the deprecated properties cast between the two enums.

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
