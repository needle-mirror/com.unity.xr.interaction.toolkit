using System;
using UnityEngine;

namespace UnityEditor.XR.Interaction.Toolkit.Interactors
{
    public partial class XRRayInteractorEditor
    {
        /// <summary><see cref="SerializedProperty"/> of the <see cref="SerializeField"/> backing <see cref="UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor.manipulateAttachTransform"/>.</summary>
        [Obsolete("m_AllowAnchorControl has been renamed in version 3.0.0. Use m_ManipulateAttachTransform instead. (UnityUpgradable) -> m_ManipulateAttachTransform", true)]
        protected SerializedProperty m_AllowAnchorControl;

        /// <summary><see cref="SerializedProperty"/> of the <see cref="SerializeField"/> backing <see cref="UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor.rotateReferenceFrame"/>.</summary>
        [Obsolete("m_AnchorRotateReferenceFrame has been renamed in version 3.0.0. Use m_RotateReferenceFrame instead. (UnityUpgradable) -> m_RotateReferenceFrame", true)]
        protected SerializedProperty m_AnchorRotateReferenceFrame;

        /// <summary><see cref="SerializedProperty"/> of the <see cref="SerializeField"/> backing <see cref="UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor.rotateMode"/>.</summary>
        [Obsolete("m_AnchorRotationMode has been renamed in version 3.0.0. Use m_RotateMode instead. (UnityUpgradable) -> m_RotateMode", true)]
        protected SerializedProperty m_AnchorRotationMode;

        /// <summary><see cref="SerializedProperty"/> of the <see cref="SerializeField"/> backing <see cref="UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor.raycastUIToolkitTriggerInteraction"/>.</summary>
        [Obsolete("m_RaycastUIDocumentTriggerInteraction has been renamed in version 7.0.0. Use m_RaycastUIToolkitTriggerInteraction instead. (UnityUpgradable) -> m_RaycastUIToolkitTriggerInteraction")]
        protected SerializedProperty m_RaycastUIDocumentTriggerInteraction;

        protected static partial class Contents
        {
            /// <summary><see cref="GUIContent"/> for <see cref="UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor.raycastUIToolkitTriggerInteraction"/>.</summary>
            [Obsolete("raycastUIDocumentTriggerInteraction has been renamed in version 7.0.0. Use raycastUIToolkitTriggerInteraction instead. (UnityUpgradable) -> raycastUIToolkitTriggerInteraction")]
            public static readonly GUIContent raycastUIDocumentTriggerInteraction = EditorGUIUtility.TrTextContent("Raycast UI Document Trigger Interaction", "Whether ray cast should include or ignore hits on trigger colliders that are UI Toolkit panel colliders (UIDocument or PanelRenderer), even if the ray cast is set to ignore triggers.");

            /// <summary>The help box message when the hit detection type is cone cast but the line type is not straight line.</summary>
            [Obsolete("coneCastRequiresStraightLineWarning has been deprecated in version 3.0.6. The warning message is no longer necessary since the configuration is now supported.", true)]
            public static readonly GUIContent coneCastRequiresStraightLineWarning = EditorGUIUtility.TrTextContent("Cone Cast requires Straight Line.");
        }
    }
}
