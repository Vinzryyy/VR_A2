using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>The weighing of the heart: the right weights bring the scale level.</summary>
    public sealed class ScaleRoom : PuzzleRoom
    {
        [SerializeField] private Transform arm;
        [SerializeField] private Transform[] pans;
        [SerializeField] private ScaleWeight[] weights;

        private readonly ScalePuzzle _puzzle = TombPuzzles.Scale();
        private float _tilt, _speed;

        public override PuzzleKind Kind => PuzzleKind.Scale;
        protected override string Answer => "Facing the shelf, use the first and the third stone from the left, and nothing else.";
        private float Target => Mathf.Clamp(_puzzle.Difference * 2.2f, -15f, 15f);

        private void Start()
        {
            _tilt = Target;
            foreach (ScaleWeight weight in weights) weight.Used += _ => Move(weight);
        }

        private void Move(ScaleWeight weight)
        {
            Outcome outcome = _puzzle.Toggle(weight.Index);
            weight.IsOnPan = _puzzle.IsUsed(weight.Index);
            if (_puzzle.IsSolved)
                foreach (ScaleWeight one in weights) one.IsLocked = true;
            Report(outcome);
        }

        private void Update()
        {
            // A soft spring, so the arm swings before it settles.
            float step = Mathf.Min(Time.deltaTime, .03f);
            _speed += ((Target - _tilt) * 14f - _speed * 2.6f) * step;
            _tilt += _speed * step;
            arm.localRotation = Quaternion.Euler(0f, 0f, _tilt);
            foreach (Transform pan in pans) pan.rotation = transform.rotation;
        }
    }
}
