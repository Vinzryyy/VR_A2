using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Four bowls that must be lit in the order of the guards' prayer.</summary>
    public sealed class FlameRoom : PuzzleRoom
    {
        [SerializeField] private FlameBowl[] bowls;

        private readonly FlamePuzzle _puzzle = new();

        public override PuzzleKind Kind => PuzzleKind.Flames;
        protected override string Answer => "The scarab, the sun on the horizon, the water, the eye.";

        private void Start()
        {
            foreach (FlameBowl bowl in bowls) bowl.Used += _ => Light(bowl);
        }

        private void Light(FlameBowl bowl)
        {
            Outcome outcome = _puzzle.Light(bowl.Sign);
            foreach (FlameBowl one in bowls) one.SetLit(_puzzle.IsLit(one.Sign));
            Report(outcome, outcome == Outcome.Wrong ? "A cold breath runs through the room, and every flame goes out." : null);
        }
    }
}
