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
        [SerializeField] private Renderer enemyRenderer;
        [SerializeField, Min(0.01f)]
        private float transitionDuration = 0.5f;


        [Header("Events")]
        [SerializeField] private UnityEvent onPetrifyStarted = new();
        [SerializeField] private UnityEvent onPetrified = new();
        [SerializeField] private UnityEvent onPetrifyEnd = new();

        private Animator _animator;
        private PushableObject _pushableObject;
        private Material _material;

        private int _animIDPetrify;
        private int _shaderIDTransitionAmount;

        private bool _petrifyAnimationCompleted = false;

        public bool IsPetrified { get; private set; }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _material = enemyRenderer.material;
            _pushableObject = GetComponent<PushableObject>();

            _animIDPetrify = Animator.StringToHash("Petrify");

            _shaderIDTransitionAmount = Shader.PropertyToID("_TransitionAmount");

            SetPushable(false);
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
            yield return TransitionShader(0f, 1f, transitionDuration);

            // Wait for the animation to reach its final pose.
            yield return new WaitUntil(() => _petrifyAnimationCompleted);

            SetPushable(true);
            onPetrified.Invoke();

            // Remain fully petrified.
            yield return new WaitForSeconds(duration);

            SetPushable(false);

            // Return to normal.
            _animator.SetBool(_animIDPetrify, false);

            yield return TransitionShader(1f, 0f, transitionDuration);

            IsPetrified = false;
            _petrifyAnimationCompleted = false;
            onPetrifyEnd.Invoke();
        }

        private IEnumerator TransitionShader(float from, float to, float duration)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float amount = Mathf.Lerp(
                    from, to, elapsed / duration);

                _material.SetFloat(
                    _shaderIDTransitionAmount, amount);

                yield return null;
            }

            _material.SetFloat(_shaderIDTransitionAmount, to);
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}