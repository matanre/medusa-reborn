using System.Collections;
using Assets.Scripts.Interactables;
using UnityEngine;
using UnityEngine.Events;

namespace Assets.Scripts.Enemies
{
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(PushableObject))]
    public class Petrifyable : MonoBehaviour
    {
        [Header("Physics")]
        [SerializeField] private GameObject[] bodyColliders;
        [SerializeField] private GameObject[] pushableColliders;

        [Header("Shader")]
        [SerializeField] private Renderer[] renderers;
        private MaterialPropertyBlock _propertyBlock;
        [SerializeField, Min(0.01f)]
        private float transitionDuration = 0.5f;

        private static readonly int TransitionAmountID =
            Shader.PropertyToID("_TransitionAmount");

        [Header("Events")]
        [SerializeField] private UnityEvent onPetrifyStarted = new();
        [SerializeField] private UnityEvent onPetrified = new();
        [SerializeField] private UnityEvent onPetrifyEnd = new();
        [SerializeField] private UnityEvent onRecoveryCompleted = new();

        [Header("Shield Adjustment")]
        [SerializeField] private Transform shield;
        [SerializeField] private Transform shieldPetrifiedPose;

        private Vector3 _shieldOriginalPosition;
        private Quaternion _shieldOriginalRotation;

        private Animator _animator;
        private PushableObject _pushableObject;
        private Material _material;

        private int _animIDPetrify;
        private bool _petrifyAnimationCompleted = false;

        public bool IsPetrified { get; private set; }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _propertyBlock = new MaterialPropertyBlock();
            _pushableObject = GetComponent<PushableObject>();

            _animIDPetrify = Animator.StringToHash("Petrify");
            SetPushable(false);

            if (shield != null)
            {
                _shieldOriginalPosition = shield.localPosition;
                _shieldOriginalRotation = shield.localRotation;
            }
        }

        private void Start()
        {
            IsPetrified = false;
        }

        public void Petrify(float duration, Transform hit)
        {
            if (IsPetrified || duration <= 0f) return;

            StartCoroutine(PetrifyRoutine(duration));
        }

        public void AnimEnemyHit()
        {
            
        }

        public void AnimShieldRaised()
        {
            _petrifyAnimationCompleted = true;
        }

        public void AnimRecoveryCompleted()
        {
            onRecoveryCompleted?.Invoke();
        }

        private void SetPushable(bool value)
        {
            foreach (var collider in bodyColliders)
            {
                collider.gameObject.SetActive(!value);
            }

            foreach (var collider in pushableColliders)
            {
                collider.gameObject.SetActive(value);
            }

            _pushableObject.enabled = value;
        }

        private IEnumerator PetrifyRoutine(float duration)
        {
            IsPetrified = true;
            _petrifyAnimationCompleted = false;

            onPetrifyStarted.Invoke();

            _animator.SetBool(_animIDPetrify, true);

            // Turn into stone.
            yield return TransitionRoutine(0f, 1f, transitionDuration);

            // Wait for the animation to reach its final pose.
            yield return new WaitUntil(() => _petrifyAnimationCompleted);

            SetPushable(true);
            onPetrified.Invoke();

            // Remain fully petrified.
            yield return new WaitForSeconds(duration);

            SetPushable(false);

            // Return to normal.
            _animator.SetBool(_animIDPetrify, false);

            yield return TransitionRoutine(1f, 0f, transitionDuration);

            IsPetrified = false;
            _petrifyAnimationCompleted = false;
            onPetrifyEnd.Invoke();
        }

        private IEnumerator TransitionRoutine(float from, float to, float duration)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float amount = Mathf.Lerp(
                    from, to, elapsed / duration);

                SetTransitionAmount(amount);
                SetShieldPose(amount);

                yield return null;
            }

            SetTransitionAmount(to);
            SetShieldPose(to);
        }

        private void SetTransitionAmount(float amount)
        {
            foreach (Renderer rend in renderers)
            {
                if (rend == null)
                    continue;

                rend.GetPropertyBlock(_propertyBlock);

                _propertyBlock.SetFloat(TransitionAmountID, amount);

                rend.SetPropertyBlock(_propertyBlock);
            }
        }

        private void SetShieldPose(float amount)
        {
            if (shield == null || shieldPetrifiedPose == null)
                return;

            amount = Mathf.Clamp01(amount);

            shield.localPosition = Vector3.Lerp(
                _shieldOriginalPosition,
                shieldPetrifiedPose.localPosition,
                amount
            );

            shield.localRotation = Quaternion.Slerp(
                _shieldOriginalRotation,
                shieldPetrifiedPose.localRotation,
                amount
            );
        }

        private void OnDisable()
        {
            SetTransitionAmount(0f);
        }
    }
}