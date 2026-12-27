using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A standing mirror that turns an eighth of a circle at a time.</summary>
    public sealed class TurnMirror : Interactable
    {
        [SerializeField] private Transform head;

        private Quaternion _target = Quaternion.identity;

        public Cell Cell => TombGrid.ToCell(transform.position);
        public bool IsLocked { get; set; }
        public override string Prompt => IsLocked ? null : "Turn the mirror";

        public void Face(int direction, bool instantly)
        {
            _target = Quaternion.Euler(0f, direction * 360f / BeamPuzzle.Directions, 0f);
            if (instantly) head.rotation = _target;
        }

        private void Update() => head.rotation = Quaternion.RotateTowards(head.rotation, _target, 220f * Time.deltaTime);
    }
}
