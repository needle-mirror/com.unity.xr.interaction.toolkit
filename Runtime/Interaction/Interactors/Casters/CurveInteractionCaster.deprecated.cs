using System;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UnityEngine.XR.Interaction.Toolkit.Interactors.Casters
{
    public partial class CurveInteractionCaster
    {
        /// <summary>
        /// (Deprecated) Whether ray cast should include or ignore hits on trigger colliders that are UI Toolkit panel colliders,
        /// even if the ray cast is set to ignore triggers.
        /// </summary>
        /// <remarks>
        /// <c>raycastUIDocumentTriggerInteraction</c> has been deprecated. Use <see cref="raycastUIToolkitTriggerInteraction"/> instead.
        /// </remarks>
        [Obsolete("raycastUIDocumentTriggerInteraction has been deprecated in version 7.0.0. Use raycastUIToolkitTriggerInteraction instead.")]
        public QueryUIDocumentInteraction raycastUIDocumentTriggerInteraction
        {
            get => (QueryUIDocumentInteraction)m_RaycastUIToolkitTriggerInteraction;
            set => m_RaycastUIToolkitTriggerInteraction = (QueryUIToolkitInteraction)value;
        }
    }
}
