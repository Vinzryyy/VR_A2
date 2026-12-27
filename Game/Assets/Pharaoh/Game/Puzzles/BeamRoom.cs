using System.Linq;
using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A sunbeam that has to be led to the crystal with five mirrors.</summary>
    public sealed class BeamRoom : PuzzleRoom
    {
        [SerializeField] private TextAsset plan;
        [SerializeField] private TurnMirror[] mirrors;
        [SerializeField] private LineRenderer beam;
        [SerializeField] private Transform end;
        [SerializeField] private GameObject crystalGlow;

        public const float Height = 1.42f;

        private BeamPuzzle _puzzle;

        public override PuzzleKind Kind => PuzzleKind.Beam;

        protected override string Answer
        {
            get
            {
                (_, int place, int turns) = _puzzle.NextStep();
                return $"Follow the light from the lens. Mirror number {place} on its way needs {turns} more {(turns == 1 ? "turn" : "turns")}.";
            }
        }

        private void Start()
        {
            _puzzle = TombPuzzles.Beam(new TombMap(plan.text));
            foreach (TurnMirror mirror in mirrors)
            {
                mirror.Face(_puzzle.Facing(mirror.Cell), true);
                mirror.Used += _ => Turn(mirror);
            }

            Draw();
        }

        private void Turn(TurnMirror mirror)
        {
            Outcome outcome = _puzzle.Turn(mirror.Cell);
            mirror.Face(_puzzle.Facing(mirror.Cell), false);
            Draw();
            if (_puzzle.IsSolved)
                foreach (TurnMirror one in mirrors) one.IsLocked = true;
            Report(outcome);
        }

        private void Draw()
        {
            Vector3[] points = _puzzle.Beam.Select(c => TombGrid.ToWorld(c) + Vector3.up * Height).ToArray();
            // A beam that hits no mirror goes on to the wall.
            bool onMirror = mirrors.Any(m => m.Cell.Equals(_puzzle.Beam[^1]));
            if (!_puzzle.IsSolved && !onMirror) points[^1] += (points[^1] - points[^2]).normalized * (TombGrid.Size / 2f);
            beam.positionCount = points.Length;
            beam.SetPositions(points);
            end.position = points[^1];
            crystalGlow.SetActive(_puzzle.IsSolved);
        }
    }
}
