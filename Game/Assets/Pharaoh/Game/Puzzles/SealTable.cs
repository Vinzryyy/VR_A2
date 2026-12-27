using System;
using System.Linq;
using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>
    /// The round table in the hall. Pieces are laid down here,
    /// then swapped in pairs until the picture is whole.
    /// </summary>
    public sealed class SealTable : Interactable
    {
        [SerializeField] private SealWedge[] wedges;
        [SerializeField] private Renderer halo;
        [SerializeField] private Light glow;

        private readonly SealPuzzle _puzzle = new(TombProgress.PieceCount);
        private int _carried;
        private SealWedge _picked;

        public event Action<Outcome> Moved;
        public event Action Laid;

        public SealPuzzle Puzzle => _puzzle;
        public override string Prompt => _carried == 0 ? null : _carried == 1 ? "Lay down the piece" : $"Lay down {_carried} pieces";
        public bool CanArrange => _puzzle.IsFull && !_puzzle.IsWhole;
        public SealWedge Picked => _picked;

        private void Awake()
        {
            foreach (SealWedge wedge in wedges) wedge.gameObject.SetActive(false);
        }

        private void Start()
        {
            Used += _ => LayDown();
            foreach (SealWedge wedge in wedges) wedge.Used += _ => Choose(wedge);
        }

        private readonly System.Collections.Generic.Queue<int> _pouch = new();

        public void Carry(PuzzleKind kind)
        {
            _pouch.Enqueue((int)kind);
            _carried = _pouch.Count;
        }

        public int SlotOf(int piece) => Enumerable.Range(0, wedges.Length).First(i => _puzzle[i] == piece);
        public SealWedge WedgeAt(int slot) => wedges[_puzzle[slot]];

        private void LayDown()
        {
            if (_carried == 0) return;
            while (_pouch.Count > 0)
            {
                int piece = _pouch.Dequeue();
                _puzzle.Place(piece);
                wedges[piece].gameObject.SetActive(true);
                wedges[piece].GoTo(SlotOf(piece), true);
            }

            _carried = 0;
            Arrange();
            Laid?.Invoke();
        }

        private void Choose(SealWedge wedge)
        {
            if (!CanArrange) return;
            if (_picked == null)
            {
                Pick(wedge);
                Moved?.Invoke(Outcome.Right);
                return;
            }

            SealWedge other = _picked;
            Pick(null);
            foreach (SealWedge one in wedges) one.IsHinted = false;
            Outcome outcome = _puzzle.Swap(SlotOf(other.Piece), SlotOf(wedge.Piece));
            Arrange();
            Moved?.Invoke(outcome);
        }

        /// <summary>Raises the two pieces that should trade places next.</summary>
        public void ShowNextSwap()
        {
            Pick(null);
            (int a, int b) = _puzzle.NextSwap();
            WedgeAt(a).IsHinted = WedgeAt(b).IsHinted = true;
        }

        private void Pick(SealWedge wedge)
        {
            _picked = wedge;
            foreach (SealWedge one in wedges) one.IsLifted = one == wedge;
        }

        private void Arrange()
        {
            for (int slot = 0; slot < wedges.Length; slot++)
                if (_puzzle[slot] >= 0) wedges[_puzzle[slot]].GoTo(slot, false);
        }

        private void Update()
        {
            float target = _puzzle.IsWhole ? 1f : 0f;
            glow.intensity = Mathf.MoveTowards(glow.intensity, target * 14f, Time.deltaTime * 7f);
            halo.transform.localScale = Vector3.one * Mathf.MoveTowards(halo.transform.localScale.x, target * 5f, Time.deltaTime * 2.5f);
        }
    }
}
