using System.Diagnostics;
using Unity.XR.CoreUtils;
using Unity.XR.CoreUtils.Bindings.Variables;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace UnityEngine.XR.Interaction.Toolkit.Filtering
{
    /// <summary>
    /// Filter component that allows for basic poke functionality
    /// and to define constraints for when the interactable will be selected.
    /// </summary>
    /// <seealso cref="XRBaseInteractable.collidersChanged"/>
    [AddComponentMenu("XR/XR Poke Filter", 11)]
    [HelpURL(XRHelpURLConstants.k_XRPokeFilter)]
    public class XRPokeFilter : MonoBehaviour, IXRPokeFilter, IPokeStateDataProvider
    {
        [SerializeField]
        [Tooltip("The interactable associated with this poke filter.")]
        XRBaseInteractable m_Interactable;

        /// <summary>
        /// The <see cref="XRBaseInteractable"/> associated with this poke filter.
        /// </summary>
        public XRBaseInteractable pokeInteractable
        {
            get => m_Interactable;
            set
            {
                if (ReferenceEquals(m_Interactable, value))
                    return;

                Unsubscribe();
                m_Interactable = value;
                m_PokeCollider = null;
                Setup();
            }
        }

        [SerializeField]
        [Tooltip("The collider used to compute bounds of the poke interaction.")]
        Collider m_PokeCollider;

        /// <summary>
        /// The <see cref="Collider"/> used to compute bounds of the poke interaction.
        /// </summary>
        public Collider pokeCollider
        {
            get => m_PokeCollider;
            set
            {
                m_PokeCollider = value;
                Setup();
            }
        }

        [SerializeField]
        [Tooltip("The settings used to fine tune the vector and offsets which dictate how the poke interaction will be evaluated.")]
        PokeThresholdDatumProperty m_PokeConfiguration = new PokeThresholdDatumProperty(new PokeThresholdData());

        /// <summary>
        /// The settings used to fine tune the vector and offsets which dictate how the poke interaction will be evaluated.
        /// </summary>
        public PokeThresholdDatumProperty pokeConfiguration
        {
            get => m_PokeConfiguration;
            set
            {
                m_PokeConfiguration = value;
                Setup();
            }
        }

        /// <inheritdoc />
        public IReadOnlyBindableVariable<PokeStateData> pokeStateData => m_PokeLogic?.pokeStateData;

        /// <summary>
        /// Whether this poke filter can process interactions.
        /// </summary>
        /// <remarks>
        /// Returns <see langword="false"/> until the filter has an interactable, a poke collider, and a Poke Threshold Datum,
        /// such as before a UI Toolkit panel creates its collider. The filter never changes its own
        /// <see cref="Behaviour.enabled"/> state.
        /// </remarks>
        /// <seealso cref="IXRSelectFilter.canProcess"/>
        /// <seealso cref="IXRInteractionStrengthFilter.canProcess"/>
        public virtual bool canProcess => isActiveAndEnabled && m_IsConfigured && m_PokeLogic != null;

        XRPokeLogic m_PokeLogic = new XRPokeLogic();

        // Whether the poke logic has an interactable, a poke collider, and a Poke Threshold Datum.
        bool m_IsConfigured;

        XRBaseInteractable m_SubscribedInteractable;

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        [Conditional("UNITY_EDITOR")]
        protected virtual void Reset()
        {
#if UNITY_EDITOR
            m_Interactable = FindPokeInteractable();
            m_PokeCollider = FindPokeCollider();
#endif
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        [Conditional("UNITY_EDITOR")]
        protected void OnValidate()
        {
#if UNITY_EDITOR
            Setup();
#endif
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        protected void Awake()
        {
            if (m_Interactable == null)
                m_Interactable = FindPokeInteractable();

            if (m_PokeCollider == null)
                m_PokeCollider = FindPokeCollider();
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        protected void Start()
        {
            if (m_Interactable == null)
                m_Interactable = FindPokeInteractable();

            if (m_PokeCollider == null)
                m_PokeCollider = FindPokeCollider();

            // Warn instead of disabling, since a missing part can be provided later (e.g. a UI Toolkit panel collider).
            if (m_Interactable == null)
            {
                Debug.LogWarning($"Could not find associated {nameof(XRBaseInteractable)} in scene." +
                    $" This {nameof(XRPokeFilter)} will not process interactions until one is assigned.", this);
            }

            if (m_PokeCollider == null)
            {
                Debug.LogWarning($"Could not find a {nameof(Collider)} associated with this filter in the scene." +
                    $" This {nameof(XRPokeFilter)} will not process interactions until a collider is added to the interactable.", this);
            }

            if (m_PokeConfiguration.Value == null)
                Debug.LogWarning("Poke Data property has been improperly configured. Please assign a Poke Threshold Datum asset if configured to Use Asset.", this);

            Setup();
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        protected void OnDestroy()
        {
            Unsubscribe();

            m_PokeLogic?.Dispose();
        }

        void OnInteractableCollidersChanged(CollidersChangedEventArgs args)
        {
            var previousCollider = m_PokeCollider;
            m_PokeCollider = FindPokeCollider();

            if (m_PokeCollider == null)
            {
                m_IsConfigured = false;
                return;
            }

            // Reinitialize the poke logic with the bounds of a newly found collider.
            if (m_PokeCollider != previousCollider)
                Setup();
        }

        /// <summary>
        /// See <see cref="MonoBehaviour"/>.
        /// </summary>
        [Conditional("UNITY_EDITOR")]
        protected void OnDrawGizmosSelected()
        {
#if UNITY_EDITOR
            if (!enabled)
                return;

            if (m_PokeLogic == null)
                Setup();

            m_PokeLogic?.DrawGizmos();
#endif
        }

        /// <inheritdoc />
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
        {
            if (interactor is IPokeStateDataProvider pokeStateDataProvider)
            {
                var pokeOffset = 0f;
                if (interactor is XRPokeInteractor pokeInteractor)
                    pokeOffset = pokeInteractor.pokeInteractionOffset;

                var pokeTransform = interactable.GetAttachTransform(interactor);
                return m_PokeLogic.MeetsRequirementsForSelectAction(
                    pokeStateDataProvider,
                    pokeTransform.position,
                    interactor.GetAttachTransform(interactable).position,
                    pokeOffset,
                    pokeTransform);
            }
            return true;
        }

        /// <inheritdoc />
        public float Process(IXRInteractor interactor, IXRInteractable interactable, float interactionStrength)
        {
            var pokeAmount = 0f;
            if (interactor is IPokeStateDataProvider)
                pokeAmount = pokeStateData?.Value.interactionStrength ?? 0f;

            return Mathf.Max(interactionStrength, pokeAmount);
        }

        void OnHoverEntered(HoverEnterEventArgs args)
        {
            if (m_PokeLogic == null)
                return;

            // Reinitialize poke logic to sync with current collider bounds.
            // This handles colliders that were resized or recreated since the last poke
            // (e.g. dynamically created UI Toolkit colliders).
            var colliderValue = FindPokeCollider();
            if (colliderValue != null)
            {
                m_PokeCollider = colliderValue;
                var interactableValue = FindPokeInteractable();
                var thresholdValue = m_PokeConfiguration.Value;
                if (interactableValue != null && thresholdValue != null)
                    m_PokeLogic.Initialize(interactableValue.GetAttachTransform(null), thresholdValue, colliderValue);
            }

            var interactor = args.interactorObject;
            var interactable = args.interactableObject;
            var interactorAttachTransform = interactor.GetAttachTransform(interactable);
            var interactableAttachTransform = interactable.GetAttachTransform(interactor);
            m_PokeLogic.OnHoverEntered(interactor, interactorAttachTransform.GetWorldPose(), interactableAttachTransform);
        }

        void OnHoverExited(HoverExitEventArgs args)
        {
            if (m_PokeLogic == null)
                return;

            m_PokeLogic.OnHoverExited(args.interactorObject);
        }

        XRBaseInteractable FindPokeInteractable()
        {
            return m_Interactable != null ? m_Interactable : GetComponentInParent<XRBaseInteractable>();
        }

        Collider FindPokeCollider()
        {
            return m_PokeCollider != null ? m_PokeCollider : GetComponentInChildren<Collider>();
        }

        /// <summary>
        /// Method that sets up this filter by initializing the <see cref="XRPokeLogic"/> object, which handles
        /// the poking logic.
        /// </summary>
        void Setup()
        {
            if (m_PokeLogic == null)
                m_PokeLogic = new XRPokeLogic();

            // This method can be called when not in play mode, but it should not modify serialized fields.
            var interactableValue = FindPokeInteractable();
            var colliderValue = FindPokeCollider();
            var thresholdValue = m_PokeConfiguration.Value;
            var isConfigured = interactableValue != null && colliderValue != null && thresholdValue != null;
            if (isConfigured)
                m_PokeLogic.Initialize(interactableValue.GetAttachTransform(null), thresholdValue, colliderValue);

            if (!Application.isPlaying)
                return;

            m_IsConfigured = isConfigured;
            if (isConfigured)
                m_PokeCollider = colliderValue;

            // Subscribe even if incomplete, so collidersChanged can provide the collider later.
            if (interactableValue != null)
                Subscribe(interactableValue);
        }

        void Subscribe(XRBaseInteractable interactable)
        {
            if (m_SubscribedInteractable == interactable)
                return;

            Unsubscribe();

            interactable.selectFilters.Add(this);
            interactable.interactionStrengthFilters.Add(this);
            interactable.hoverEntered.AddListener(OnHoverEntered);
            interactable.hoverExited.AddListener(OnHoverExited);
            interactable.collidersChanged += OnInteractableCollidersChanged;

            m_SubscribedInteractable = interactable;
        }

        void Unsubscribe()
        {
            if (m_SubscribedInteractable == null)
                return;

            m_SubscribedInteractable.selectFilters.Remove(this);
            m_SubscribedInteractable.interactionStrengthFilters.Remove(this);
            m_SubscribedInteractable.hoverEntered.RemoveListener(OnHoverEntered);
            m_SubscribedInteractable.hoverExited.RemoveListener(OnHoverExited);
            m_SubscribedInteractable.collidersChanged -= OnInteractableCollidersChanged;

            m_SubscribedInteractable = null;
        }
    }
}
