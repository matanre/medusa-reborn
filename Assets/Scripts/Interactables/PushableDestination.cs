using UnityEngine;

namespace Assets.Scripts.Interactables
{
    [RequireComponent(typeof(BoxCollider))]
    public class PushableDestination : MonoBehaviour
    {
        [SerializeField] private PushableObject pushable;

        public bool IsReached { get; private set; }

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsReached || pushable == null)
                return;

            if (other.GetComponentInParent<PushableObject>() != pushable)
                return;

            IsReached = true;
        }
    }
}
