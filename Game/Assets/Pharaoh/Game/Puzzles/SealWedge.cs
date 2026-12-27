using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>One piece of the seal while it lies on the table.</summary>
    public sealed class SealWedge : Interactable
    {
        [SerializeField] private SealTable table;
        [SerializeField] private int piece;

        private Quaternion _turn = Quaternion.identity;
        private float _lift;

        public int Piece => piece;
        public bool IsLifted { get; set; }
        public bool IsHinted { get; set; }

        public override string Prompt =>
            !table.CanArrange ? table.Prompt : table.Picked == null ? "Pick up this piece" : IsLifted ? "Put it back" : "Swap with this piece";

        public void GoTo(int slot, bool instantly)
        {
            _turn = Quaternion.Euler(0f, slot * 360f / TombProgress.PieceCount, 0f);
            if (!instantly) return;
            transform.localRotation = _turn;
            _lift = .5f;
        }

        private void Update()
        {
            bool moving = Quaternion.Angle(transform.localRotation, _turn) > 1f;
            _lift = Mathf.MoveTowards(_lift, IsLifted || moving ? .16f : IsHinted ? .09f : 0f, Time.deltaTime * .6f);
            transform.localRotation = Quaternion.RotateTowards(transform.localRotation, _turn, 260f * Time.deltaTime);
            transform.localPosition = Vector3.up * _lift;
        }
    }
}
