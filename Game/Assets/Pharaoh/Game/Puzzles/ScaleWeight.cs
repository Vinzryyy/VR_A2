using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A stone weight that moves between its shelf and the scale.</summary>
    public sealed class ScaleWeight : Interactable
    {
        [SerializeField] private int index;
        [SerializeField] private Transform shelf;
        [SerializeField] private Transform pan;

        private float _way;

        public int Index => index;
        public bool IsOnPan { get; set; }
        public bool IsLocked { get; set; }
        public override string Prompt => IsLocked ? null : IsOnPan ? "Take the weight back" : "Put the weight on the scale";

        private void Update()
        {
            _way = Mathf.MoveTowards(_way, IsOnPan ? 1f : 0f, Time.deltaTime * 1.7f);
            float k = Mathf.SmoothStep(0f, 1f, _way);
            transform.position = Vector3.Lerp(shelf.position, pan.position, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .7f);
        }
    }
}
