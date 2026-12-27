using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Finds what the explorer is looking at.</summary>
    public sealed class Interactor : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Hands hands;
        [SerializeField] private float reach = 2.7f;

        public Interactable Target { get; private set; }
        public string Prompt => Target != null ? Target.Prompt(hands) : null;

        private void Update() => Target = Look();

        private Interactable Look()
        {
            var ray = new Ray(head.position, head.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, reach) && !Physics.SphereCast(ray, .12f, out hit, reach)) return null;
            var found = hit.collider.GetComponentInParent<Interactable>();
            return found != null && found.Prompt(hands) != null ? found : null;
        }

        public void UseTarget()
        {
            if (Target != null) Target.Use();
        }
    }
}
