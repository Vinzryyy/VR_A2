using System;
using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A floor of signs. Only one tile in each row carries the explorer.</summary>
    public sealed class PathRoom : PuzzleRoom
    {
        [SerializeField] private Transform walker;
        [SerializeField] private Transform start;
        [SerializeField] private Transform[] tiles;
        [SerializeField] private Vector2 tileSize;
        [SerializeField] private Material dim;
        [SerializeField] private Material lit;

        /// <summary>Only the middle of a tile counts, so nobody falls for brushing an edge.</summary>
        private const float Inner = .72f;

        private readonly PathPuzzle _puzzle = new();
        private float _rest;

        public event Action<Vector3> ThrownBack;

        public override PuzzleKind Kind => PuzzleKind.Path;

        protected override string Answer
        {
            get
            {
                int row = _puzzle.Cleared;
                int column = Array.IndexOf(PathPuzzle.Tiles[row], PathPuzzle.Order[row]);
                return $"Row {row + 1}: with the entrance behind you, tile {Columns - column} from the left.";
            }
        }

        public static int Rows => PathPuzzle.Tiles.Length;
        public static int Columns => PathPuzzle.Tiles[0].Length;

        public Vector3 TilePosition(int row, int column) => tiles[row * Columns + column].position;

        public override void Follow(LevelRules rules)
        {
            base.Follow(rules);
            _puzzle.KeepsProgress = rules.KeepsProgress;
        }

        private void Update()
        {
            _rest -= Time.deltaTime;
            if (!_puzzle.IsSolved && _rest <= 0f && TryFindTile(out int row, out int column)) Step(row, column);
            for (int i = 0; i < tiles.Length; i++)
            {
                Vector3 place = tiles[i].localPosition;
                place.y = Mathf.MoveTowards(place.y, 0f, Time.deltaTime * .25f);
                tiles[i].localPosition = place;
            }
        }

        private bool TryFindTile(out int row, out int column)
        {
            Vector3 local = transform.InverseTransformPoint(walker.position);
            float x = local.x / tileSize.x, z = -local.z / tileSize.y;
            (row, column) = (Mathf.FloorToInt(z), Mathf.FloorToInt(x));
            return row >= 0 && row < Rows && column >= 0 && column < Columns && local.y < 1f
                && Mathf.Abs(x - column - .5f) < Inner / 2f && Mathf.Abs(z - row - .5f) < Inner / 2f;
        }

        private void Step(int row, int column)
        {
            Outcome outcome = _puzzle.Step(row, column);
            if (outcome == Outcome.Nothing) return;
            for (int i = 0; i < tiles.Length; i++)
                tiles[i].GetComponentInChildren<SignMark>().Show(i / Columns < _puzzle.Cleared ? lit : dim);

            Transform tile = tiles[row * Columns + column];
            tile.localPosition += Vector3.down * (outcome == Outcome.Wrong ? .10f : .03f);
            if (outcome == Outcome.Wrong)
            {
                _rest = 1.2f;
                ThrownBack?.Invoke(start.position);
            }

            Report(outcome, outcome == Outcome.Wrong ? _puzzle.KeepsProgress && _puzzle.Cleared > 0 ? "The river carries you back, but the rows you found stay safe." : "The floor gives way, and the river carries you back." : null);
        }
    }
}
