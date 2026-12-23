using System.Collections;
using UnityEngine;

namespace Assets.Scripts.Player
{
    public class GazeVisuals : MonoBehaviour
    {
        [SerializeField] private GameObject gazeEffectRoot;

        private Renderer[] _gazeEffectRenderers;
        private bool _gazeAnimating;
        private Coroutine _glowCoroutine;

        private void Awake()
        {
            if (gazeEffectRoot == null)
            {
                Debug.LogWarning("MISSING EFFECT ROOT OBJECT");
                return;
            }

            _gazeEffectRenderers = gazeEffectRoot.GetComponentsInChildren<Renderer>();

            SetGlow(false);
        }

        // Called by the Gaze animation event
        public void DoGaze()
        {
            if (_glowCoroutine != null)
                StopCoroutine(_glowCoroutine);

            _glowCoroutine = StartCoroutine(GlowRoutine());
        }

        // called by Unity event
        public void DoAfterGaze()
        {
            _gazeAnimating = false;
        }

        private IEnumerator GlowRoutine()
        {
            _gazeAnimating = true;
            SetGlow(true);
            
            yield return new WaitUntil(() => !_gazeAnimating);
            
            SetGlow(false);

            _glowCoroutine = null;
        }

        private void SetGlow(bool enabled)
        {
            gazeEffectRoot.SetActive(enabled);
        }
    }

}