using System;
using System.Collections.Generic;
using System.Linq;

namespace Pharaoh.Core
{
    public enum Outcome { Nothing, Right, Wrong, Solved }

    /// <summary>Four flames that must be lit in the order of the prayer. A mistake puts all of them out.</summary>
    public sealed class FlamePuzzle
    {
        public static readonly Sign[] Order = { Sign.Scarab, Sign.Horizon, Sign.Water, Sign.Eye };

        /// <summary>A wrong bowl leaves the lit ones burning.</summary>
        public bool KeepsProgress { get; set; }

        public int Lit { get; private set; }
        public bool IsSolved => Lit == Order.Length;

        public bool IsLit(Sign sign) => Array.IndexOf(Order, sign) < Lit;

        public Outcome Light(Sign sign)
        {
            if (IsSolved || IsLit(sign)) return Outcome.Nothing;
            if (sign != Order[Lit])
            {
                if (!KeepsProgress) Lit = 0;
                return Outcome.Wrong;
            }

            Lit++;
            return IsSolved ? Outcome.Solved : Outcome.Right;
        }
    }

    /// <summary>
    /// A beam of light on the floor plan. Mirrors face one of eight directions, clockwise from north,
    /// and reflect only from the front.
    /// </summary>
    public sealed class BeamPuzzle
    {
        public const int Directions = 8;
        private const int LongestBeam = 64;

        private static readonly Cell[] Steps =
            { new(0, -1), new(1, -1), new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1) };

        private readonly Func<Cell, bool> _isOpen;
        private readonly Cell _source, _crystal;
        private readonly int _heading;
        private readonly Dictionary<Cell, int> _mirrors;

        public BeamPuzzle(Func<Cell, bool> isOpen, Cell source, int heading, Cell crystal, IEnumerable<(Cell cell, int facing)> mirrors)
        {
            (_isOpen, _source, _heading, _crystal) = (isOpen, source, heading, crystal);
            _mirrors = mirrors.ToDictionary(m => m.cell, m => m.facing);
            Trace();
        }

        /// <summary>Corners of the beam, from the source to where it ends.</summary>
        public IReadOnlyList<Cell> Beam { get; private set; }

        public bool IsSolved { get; private set; }

        public int Facing(Cell mirror) => _mirrors[mirror];

        public Outcome Turn(Cell mirror)
        {
            if (IsSolved) return Outcome.Nothing;
            _mirrors[mirror] = (_mirrors[mirror] + 1) % Directions;
            Trace();
            return IsSolved ? Outcome.Solved : Outcome.Right;
        }

        /// <summary>
        /// The first mirror along the light that stands wrong: its place in the beam, counted from 1,
        /// and the turns it needs. Works from every state, also when the light runs into a wall.
        /// </summary>
        public (Cell mirror, int place, int turns) NextStep()
        {
            var now = new Dictionary<Cell, int>(_mirrors);
            Cell[] order = MirrorsOnBeam().ToArray();
            Solve(new HashSet<Cell>());
            var solution = new Dictionary<Cell, int>(_mirrors);
            foreach (Cell cell in now.Keys) _mirrors[cell] = now[cell];
            Trace();
            int wrong = Array.FindIndex(order, c => now[c] != solution[c]);
            if (wrong < 0) return default;
            Cell mirror = order[wrong];
            return (mirror, wrong + 1, (solution[mirror] - now[mirror] + Directions) % Directions);
        }

        private IEnumerable<Cell> MirrorsOnBeam() => Beam.Where(_mirrors.ContainsKey).Distinct();

        /// <summary>Follows the light and tries every facing of each mirror it meets.</summary>
        private bool Solve(HashSet<Cell> tried)
        {
            Trace();
            if (IsSolved) return true;
            Cell[] open = MirrorsOnBeam().Where(c => !tried.Contains(c)).Take(1).ToArray();
            if (open.Length == 0) return false;
            Cell mirror = open[0];
            int before = _mirrors[mirror];
            tried.Add(mirror);
            for (int facing = 0; facing < Directions; facing++)
            {
                _mirrors[mirror] = facing;
                if (Solve(tried)) return true;
            }

            tried.Remove(mirror);
            _mirrors[mirror] = before;
            return false;
        }

        private void Trace()
        {
            var corners = new List<Cell> { _source };
            Cell at = _source, step = Steps[_heading];
            for (int i = 0; i < LongestBeam; i++)
            {
                Cell next = at + step;
                if (!_isOpen(next)) break;
                at = next;
                if (at.Equals(_crystal)) break;
                if (!_mirrors.TryGetValue(at, out int facing)) continue;
                if (!Reflect(step, Steps[facing], out step)) break;
                corners.Add(at);
            }

            corners.Add(at);
            Beam = corners;
            IsSolved = at.Equals(_crystal);
        }

        private static bool Reflect(Cell beam, Cell normal, out Cell reflected)
        {
            int dot = beam.X * normal.X + beam.Row * normal.Row, size = normal.X * normal.X + normal.Row * normal.Row;
            reflected = new Cell(beam.X - 2 * dot * normal.X / size, beam.Row - 2 * dot * normal.Row / size);
            // Straight back into the source is as good as blocked.
            return dot < 0 && !(reflected.X == -beam.X && reflected.Row == -beam.Row);
        }
    }

    /// <summary>A heart on one side of the scale, loose weights for the other.</summary>
    public sealed class ScalePuzzle
    {
        private readonly int _heart;
        private readonly int[] _weights;
        private readonly bool[] _used;

        public ScalePuzzle(int heart, params int[] weights) => (_heart, _weights, _used) = (heart, weights, new bool[weights.Length]);

        /// <summary>Positive when the weights are heavier than the heart.</summary>
        public int Difference => _weights.Where((_, i) => _used[i]).Sum() - _heart;

        public bool IsSolved => Difference == 0;
        public bool IsUsed(int weight) => _used[weight];

        public Outcome Toggle(int weight)
        {
            if (IsSolved) return Outcome.Nothing;
            _used[weight] = !_used[weight];
            return IsSolved ? Outcome.Solved : Outcome.Right;
        }
    }

    /// <summary>Rows of floor tiles. Each row has one safe tile, and a cleared row is safe everywhere.</summary>
    public sealed class PathPuzzle
    {
        public static readonly Sign[] Order = { Sign.Water, Sign.Feather, Sign.Horizon, Sign.Ankh };

        public static readonly Sign[][] Tiles =
        {
            new[] { Sign.Eye, Sign.Cobra, Sign.Ankh, Sign.Crook, Sign.Water, Sign.Scarab },
            new[] { Sign.Ibis, Sign.Feather, Sign.Horizon, Sign.Seated, Sign.Cobra, Sign.Water },
            new[] { Sign.Ankh, Sign.Scarab, Sign.Eye, Sign.Horizon, Sign.Feather, Sign.Crook },
            new[] { Sign.Horizon, Sign.Water, Sign.Ankh, Sign.Ibis, Sign.Seated, Sign.Eye }
        };

        /// <summary>A wrong tile leaves the rows behind it safe.</summary>
        public bool KeepsProgress { get; set; }

        public int Cleared { get; private set; }
        public bool IsSolved => Cleared == Order.Length;

        public Outcome Step(int row, int column)
        {
            if (row < Cleared) return Outcome.Nothing;
            if (row > Cleared || Tiles[row][column] != Order[row])
            {
                if (!KeepsProgress) Cleared = 0;
                return Outcome.Wrong;
            }

            Cleared++;
            return IsSolved ? Outcome.Solved : Outcome.Right;
        }
    }

    /// <summary>Nine barrels in a square. The guardians' four remarks leave exactly one.</summary>
    public sealed class BarrelPuzzle
    {
        public const Sign Answer = Sign.Feather;

        public static readonly Sign[,] Grid =
        {
            { Sign.Eye, Sign.Cobra, Sign.Water },
            { Sign.Ibis, Sign.Horizon, Sign.Crook },
            { Sign.Scarab, Sign.Feather, Sign.Seated }
        };

        public bool IsSolved { get; private set; }

        public Outcome Open(Sign sign)
        {
            if (IsSolved) return Outcome.Nothing;
            IsSolved = sign == Answer;
            return IsSolved ? Outcome.Solved : Outcome.Wrong;
        }
    }

    /// <summary>
    /// The round seal, cut into equal wedges. It is whole when every wedge has its right neighbour,
    /// wherever the picture starts.
    /// </summary>
    public sealed class SealPuzzle
    {
        private readonly int[] _slots;

        public SealPuzzle(int pieces) => _slots = Enumerable.Repeat(-1, pieces).ToArray();

        public int this[int slot] => _slots[slot];
        public bool IsFull => Array.IndexOf(_slots, -1) < 0;
        public bool IsWhole => IsFull && Enumerable.Range(0, _slots.Length).All(i => _slots[(i + 1) % _slots.Length] == (_slots[i] + 1) % _slots.Length);

        /// <summary>Puts a piece in the next free slot. The last piece never completes the picture by luck.</summary>
        public void Place(int piece)
        {
            if (Array.IndexOf(_slots, piece) >= 0) return;
            _slots[Array.IndexOf(_slots, -1)] = piece;
            if (IsWhole) (_slots[0], _slots[2]) = (_slots[2], _slots[0]);
        }

        /// <summary>Two slots to trade that bring the picture one step closer to whole.</summary>
        public (int a, int b) NextSwap()
        {
            if (!IsFull || IsWhole) throw new InvalidOperationException("Nothing to trade");
            for (int slot = 1; ; slot++)
            {
                int wanted = (_slots[slot - 1] + 1) % _slots.Length;
                if (_slots[slot] != wanted) return (slot, Array.IndexOf(_slots, wanted));
            }
        }

        public Outcome Swap(int a, int b)
        {
            if (!IsFull || IsWhole || a == b) return Outcome.Nothing;
            (_slots[a], _slots[b]) = (_slots[b], _slots[a]);
            return IsWhole ? Outcome.Solved : Outcome.Right;
        }
    }

    /// <summary>The numbers and places of the puzzles as they are built into the tomb.</summary>
    public static class TombPuzzles
    {
        public const int Heart = 11, East = 2;
        public static readonly int[] Weights = { 5, 8, 2, 3 };
        public static readonly Cell BeamSource = new(7, 1), BeamCrystal = new(10, 1);
        public static readonly (Cell cell, int facing)[] Mirrors =
            { (new(9, 1), 2), (new(9, 3), 1), (new(7, 3), 4), (new(7, 2), 1), (new(10, 2), 3) };

        public static BeamPuzzle Beam(TombMap map) => new(map.IsOpen, BeamSource, East, BeamCrystal, Mirrors);
        public static ScalePuzzle Scale() => new(Heart, Weights);
    }
}
