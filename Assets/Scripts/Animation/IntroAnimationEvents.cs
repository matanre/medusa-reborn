using Assets.Scripts.Sequences;
using UnityEngine;

namespace Assets.Scripts.Animation
{
    public class IntroAnimationEvents : MonoBehaviour
    {
        [SerializeField] private IntroCutscene introCutscene;

        public void CompleteIntro()
        {
            if (introCutscene != null)
                introCutscene.CompleteIntro();
        }
    }
}