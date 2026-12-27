using System;
using System.Collections.Generic;

namespace Pharaoh.Core
{
    public enum PuzzleKind { Flames, Beam, Scale, Path, Barrels }

    /// <summary>Order of the signs in the texture made by Blender/textures.py.</summary>
    public enum Sign { Ankh, Eye, Water, Reed, Horizon, Ibis, Cobra, Scarab, Feather, Crook, Mouth, Seated }

    public enum Step { FollowLight, HearGuard, FindPieces, RestoreSeal, EnterPortal, Escaped }

    /// <summary>
    /// How far the explorer has come. The current step is worked out from what has happened,
    /// so the five puzzles can be solved in any order, even before the first talk.
    /// </summary>
    public sealed class TombProgress
    {
        public static readonly int PieceCount = Enum.GetValues(typeof(PuzzleKind)).Length;

        private readonly HashSet<PuzzleKind> _taken = new();
        private bool _inHall, _heard, _whole, _escaped;

        public event Action<Step> StepChanged;

        public int Taken => _taken.Count;

        public Step Step =>
            _escaped ? Step.Escaped
            : _whole ? Step.EnterPortal
            : Taken == PieceCount ? Step.RestoreSeal
            : _heard ? Step.FindPieces
            : _inHall ? Step.HearGuard
            : Step.FollowLight;

        public bool HasTaken(PuzzleKind kind) => _taken.Contains(kind);

        public void ReachHall() => Change(() => _inHall = true);
        public void HearGuard() => Change(() => _inHall = _heard = true);
        public void TakePiece(PuzzleKind kind) => Change(() => _taken.Add(kind));

        public void RestoreSeal()
        {
            if (Taken == PieceCount) Change(() => _whole = true);
        }

        public void EnterPortal()
        {
            if (_whole) Change(() => _escaped = true);
        }

        private void Change(Action change)
        {
            Step before = Step;
            change();
            if (Step != before) StepChanged?.Invoke(Step);
        }
    }
}
