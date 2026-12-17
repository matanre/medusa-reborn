using System.Collections;
using UnityEngine;

namespace Assets.Scripts.Player.Gaze
{
    public class GazeVisuals : MonoBehaviour
    {
        [Header("Eye Glow")]
        [SerializeField] private Renderer[] eyeGlowRenderers;
        [SerializeField] private float glowDuration = 0.5f;

        private Coroutine glowCoroutine;

        private void Awake()
        {
            SetGlow(false);
        }

        // Called by the Gaze animation event
        public void DoGaze()
        {
            if (glowCoroutine != null)
                StopCoroutine(glowCoroutine);

            glowCoroutine = StartCoroutine(GlowRoutine());
        }

        private IEnumerator GlowRoutine()
        {
            SetGlow(true);

            yield return new WaitForSeconds(glowDuration);

            SetGlow(false);

            glowCoroutine = null;
        }

        private void SetGlow(bool enabled)
        {
            foreach (Renderer renderer in eyeGlowRenderers)
            {
                renderer.enabled = enabled;
            }
        }
    }

}