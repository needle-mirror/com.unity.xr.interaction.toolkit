using System;
using UnityEngine;

namespace UnityEditor.XR.Interaction.Toolkit.Interactors
{
    public partial class XRPokeInteractorEditor
    {
        /// <summary><see cref="SerializedProperty"/> of the <see cref="SerializeField"/> backing <see cref="UnityEngine.XR.Interaction.Toolkit.Interactors.XRPokeInteractor.uiToolkitTriggerInteraction"/>.</summary>
        [Obsolete("m_UIDocumentTriggerInteraction has been renamed in version 7.0.0. Use m_UIToolkitTriggerInteraction instead. (UnityUpgradable) -> m_UIToolkitTriggerInteraction")]
        protected SerializedProperty m_UIDocumentTriggerInteraction;

        protected static partial class Contents
        {
            /// <summary><see cref="GUIContent"/> for <see cref="UnityEngine.XR.Interaction.Toolkit.Interactors.XRPokeInteractor.uiToolkitTriggerInteraction"/>.</summary>
            [Obsolete("uiDocumentTriggerInteraction has been renamed in version 7.0.0. Use uiToolkitTriggerInteraction instead. (UnityUpgradable) -> uiToolkitTriggerInteraction")]
            public static readonly GUIContent uiDocumentTriggerInteraction = EditorGUIUtility.TrTextContent("UI Document Trigger Interaction", "Whether physics cast should include or ignore hits on trigger colliders that are UI Toolkit panel colliders (UIDocument or PanelRenderer), even if the physics cast is set to ignore triggers.");
        }
    }
}
