using System;
using System.Collections.Generic;

namespace Pharaoh.Core
{
    public enum TreasureKind { Rose, Flame, Mirror, Osiris, Web }

    /// <summary>Order of the signs in the texture made by Blender/textures.py.</summary>
    public enum Sign { Ankh, Eye, Water, Reed, Horizon, Ibis, Cobra, Scarab, Feather, Crook, Mouth, Seated }

    public enum Step { FollowLight, HearGuard, FindTreasures, FindScarab, UsePlate, EnterPortal, Escaped }

    /// <summary>
    /// The rules of the tomb. The current step is worked out from what has happened,
    /// so doing things early or out of order can never break the story.
    /// </summary>
    public sealed class TombProgress
    {
        public const Sign BarrelAnswer = Sign.Feather, PlateAnswer = Sign.Ankh;
        public static readonly int TreasureCount = Enum.GetValues(typeof(TreasureKind)).Length;

        private readonly HashSet<TreasureKind> _placed = new();
        private bool _inHall, _heard, _scarab, _gate, _escaped;

        public event Action<Step> StepChanged;
        public event Action HallOpened, GateOpened;

        public int Placed => _placed.Count;
        public int WrongTries { get; private set; }

        public Step Step =>
            _escaped ? Step.Escaped
            : _gate ? Step.EnterPortal
            : _scarab ? Step.UsePlate
            : Placed == TreasureCount ? Step.FindScarab
            : _heard ? Step.FindTreasures
            : _inHall ? Step.HearGuard
            : Step.FollowLight;

        public bool IsPlaced(TreasureKind kind) => _placed.Contains(kind);

        public void ReachHall() => Change(() => _inHall = true);
        public void HearGuard() => Change(() => _inHall = _heard = true);

        /// <summary>Returns false when the treasure does not match the riddle of the pedestal.</summary>
        public bool Place(TreasureKind treasure, TreasureKind riddle)
        {
            if (treasure != riddle) return Miss();
            bool wasOpen = Placed == TreasureCount;
            Change(() => _placed.Add(treasure));
            if (!wasOpen && Placed == TreasureCount) HallOpened?.Invoke();
            return true;
        }

        public bool OpenBarrel(Sign sign)
        {
            if (sign != BarrelAnswer) return Miss();
            Change(() => _scarab = true);
            return true;
        }

        public bool PressPlate(Sign sign)
        {
            if (!_scarab || _gate) return false;
            if (sign != PlateAnswer) return Miss();
            Change(() => _gate = true);
            GateOpened?.Invoke();
            return true;
        }

        public void EnterPortal()
        {
            if (_gate) Change(() => _escaped = true);
        }

        private bool Miss()
        {
            WrongTries++;
            return false;
        }

        private void Change(Action change)
        {
            Step before = Step;
            change();
            if (Step != before) StepChanged?.Invoke(Step);
        }
    }
}
