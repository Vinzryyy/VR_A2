using System;
using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A room with one puzzle. Solving it reveals a piece of the seal.</summary>
    public abstract class PuzzleRoom : MonoBehaviour
    {
        [SerializeField] private Piece piece;
        [SerializeField, TextArea] private string[] hints;
        [SerializeField] private Transform entrance;

        /// <summary>Raised for every move with what came of it.</summary>
        public event Action<PuzzleRoom, Outcome> Moved;

        public event Action<string> Said;

        public abstract PuzzleKind Kind { get; }
        public Piece Piece => piece;
        public HintLadder Hints { get; private set; }

        /// <summary>The last hint. It may depend on how far the puzzle is.</summary>
        protected abstract string Answer { get; }
        public Vector3 Entrance => entrance.position;

        /// <summary>Sets what the chosen level changes in this room.</summary>
        public virtual void Follow(LevelRules rules) => Hints.GivesAnswer = rules.GivesAnswer;

        private void Awake() => Hints = new HintLadder(hints, () => Answer);

        protected void Report(Outcome outcome, string text = null)
        {
            if (outcome == Outcome.Nothing) return;
            if (text != null) Said?.Invoke(text);
            if (outcome == Outcome.Solved) piece.Reveal();
            Moved?.Invoke(this, outcome);
        }
    }
}
