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
            Debug.Log("DO GAZE");

            if (_glowCoroutine != null)
                StopCoroutine(_glowCoroutine);

            _glowCoroutine = StartCoroutine(GlowRoutine());
        }

        // called by Unity event
        public void DoAfterGaze()
        {
            Debug.Log("AFTER GAZE");
            _gazeAnimating = false;
        }

        private IEnumerator GlowRoutine()
        {
            _gazeAnimating = true;
            SetGlow(true);
            
            Debug.Log("GLOW START");
            yield return new WaitUntil(() => !_gazeAnimating);
            Debug.Log("GLOW END");
            
            SetGlow(false);

            _glowCoroutine = null;
        }

        private void SetGlow(bool enabled)
        {
            gazeEffectRoot.SetActive(enabled);

            //foreach (Renderer renderer in _gazeEffectRenderers)
            //{
            //    renderer.enabled = enabled;
            //}
        }
    }

}