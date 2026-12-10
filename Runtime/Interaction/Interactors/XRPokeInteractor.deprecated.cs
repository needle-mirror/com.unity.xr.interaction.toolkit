using System;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace UnityEngine.XR.Interaction.Toolkit.Interactors
{
    public partial class XRPokeInteractor
    {
        /// <summary>
        /// (Deprecated) Whether physics casts should include or ignore hits on trigger colliders that are UI Toolkit panel colliders,
        /// even if the physics cast is set to ignore triggers.
        /// </summary>
        /// <remarks>
        /// <c>uiDocumentTriggerInteraction</c> has been deprecated. Use <see cref="uiToolkitTriggerInteraction"/> instead.
        /// </remarks>
        [Obsolete("uiDocumentTriggerInteraction has been deprecated in version 7.0.0. Use uiToolkitTriggerInteraction instead.")]
        public QueryUIDocumentInteraction uiDocumentTriggerInteraction
        {
            get => (QueryUIDocumentInteraction)m_UIToolkitTriggerInteraction;
            set => m_UIToolkitTriggerInteraction = (QueryUIToolkitInteraction)value;
        }
    }
}
