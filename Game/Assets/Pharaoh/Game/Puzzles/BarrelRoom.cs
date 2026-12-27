using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Nine barrels. What the guardians of the maze say leaves only one.</summary>
    public sealed class BarrelRoom : PuzzleRoom
    {
        [SerializeField] private Barrel[] barrels;

        private readonly BarrelPuzzle _puzzle = new();

        public override PuzzleKind Kind => PuzzleKind.Barrels;
        protected override string Answer => "Tip over the barrel with the feather.";

        private void Start()
        {
            foreach (Barrel barrel in barrels) barrel.Used += _ => Open(barrel);
        }

        private void Open(Barrel barrel)
        {
            barrel.Tip();
            Outcome outcome = _puzzle.Open(barrel.Sign);
            Report(outcome, outcome == Outcome.Wrong ? "Nothing but dust and an old smell." : null);
        }
    }
}
