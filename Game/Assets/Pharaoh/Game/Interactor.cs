using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Finds what the explorer is looking at.</summary>
    public sealed class Interactor : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private float reach = 2.7f;

        /// <summary>How far beside the middle of the view something may be and still be meant.</summary>
        private const float Aside = 24f, AssistReach = 3f;

        private readonly Collider[] _near = new Collider[48];

        public Interactable Target { get; private set; }
        public string Prompt => Target != null ? Target.Prompt : null;

        private void Update() => Target = Look();

        private Interactable Look()
        {
            var ray = new Ray(head.position, head.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, reach) || Physics.SphereCast(ray, .12f, out hit, reach))
            {
                var found = hit.collider.GetComponentInParent<Interactable>();
                if (found != null && found.Prompt != null) return found;
            }

            return Nearby();
        }

        /// <summary>Nobody has to aim exactly: the usable thing closest to the middle of the view counts.</summary>
        private Interactable Nearby()
        {
            Interactable best = null;
            float smallest = Aside;
            int count = Physics.OverlapSphereNonAlloc(head.position, AssistReach, _near);
            for (int i = 0; i < count; i++)
            {
                var item = _near[i].GetComponentInParent<Interactable>();
                if (item == null || item.Prompt == null) continue;
                Vector3 to = _near[i].bounds.center - head.position;
                float angle = Vector3.Angle(head.forward, to);
                if (angle >= smallest) continue;
                if (Physics.Raycast(head.position, to, out RaycastHit hit, to.magnitude) && hit.collider.GetComponentInParent<Interactable>() != item) continue;
                (best, smallest) = (item, angle);
            }

            return best;
        }

        public void UseTarget()
        {
            if (Target != null) Target.Use();
        }
    }
}
