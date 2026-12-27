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

        public override void Follow(LevelRules rules)
        {
            base.Follow(rules);
            _puzzle.KeepsProgress = rules.KeepsProgress;
        }

        private void Start()
        {
            foreach (FlameBowl bowl in bowls) bowl.Used += _ => Light(bowl);
        }

        private void Light(FlameBowl bowl)
        {
            Outcome outcome = _puzzle.Light(bowl.Sign);
            foreach (FlameBowl one in bowls) one.SetLit(_puzzle.IsLit(one.Sign));
            Report(outcome, outcome == Outcome.Wrong ? _puzzle.KeepsProgress ? "This bowl stays cold. Another sign comes first." : "A cold breath runs through the room, and every flame goes out." : null);
        }
    }
}
