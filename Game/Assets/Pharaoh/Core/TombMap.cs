using System;
using System.Collections.Generic;

namespace Pharaoh.Core
{
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X, Row;

        public Cell(int x, int row) => (X, Row) = (x, row);
        public bool Equals(Cell other) => X == other.X && Row == other.Row;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => X * 397 ^ Row;
        public override string ToString() => $"({X}, {Row})";
        public static Cell operator +(Cell a, Cell b) => new(a.X + b.X, a.Row + b.Row);
    }

    /// <summary>The floor plan, read from a text file. '#' is rock, everything else can be walked on.
    /// A lower-case letter has something standing in the middle, so walks go around it.</summary>
    public sealed class TombMap
    {
        public const char Rock = '#', SealedDoor = 'D';

        public static readonly Cell[] Directions = { new(0, -1), new(1, 0), new(0, 1), new(-1, 0) };

        private readonly string[] _rows;

        public TombMap(string text)
        {
            _rows = text.Replace("\r", "").TrimEnd('\n').Split('\n');
            foreach (string row in _rows)
                if (row.Length != Width) throw new FormatException("Every row of the map must have the same width.");
        }

        public int Width => _rows[0].Length;
        public int Height => _rows.Length;

        public char this[Cell cell] =>
            cell.Row < 0 || cell.Row >= Height || cell.X < 0 || cell.X >= Width ? Rock : _rows[cell.Row][cell.X];

        /// <summary>The room a cell belongs to, as an upper-case letter.</summary>
        public char Room(Cell cell) => char.ToUpperInvariant(this[cell]);

        public bool IsOpen(Cell cell) => this[cell] != Rock;

        public IEnumerable<Cell> OpenCells()
        {
            for (int row = 0; row < Height; row++)
                for (int x = 0; x < Width; x++)
                    if (IsOpen(new Cell(x, row))) yield return new Cell(x, row);
        }

        /// <summary>
        /// Shortest walk including both ends, or an empty list when there is none.
        /// Goes around columns and tables, and past them only when nothing else is left.
        /// </summary>
        public List<Cell> Path(Cell from, Cell to, Func<Cell, bool> blocked = null)
        {
            List<Cell> path = Search(from, to, blocked, true);
            return path.Count > 0 ? path : Search(from, to, blocked, false);
        }

        private List<Cell> Search(Cell from, Cell to, Func<Cell, bool> blocked, bool avoid)
        {
            var cameFrom = new Dictionary<Cell, Cell> { [from] = from };
            var queue = new Queue<Cell>();
            queue.Enqueue(from);
            while (queue.Count > 0 && !cameFrom.ContainsKey(to))
            {
                Cell current = queue.Dequeue();
                foreach (Cell direction in Directions)
                {
                    Cell next = current + direction;
                    bool around = avoid && char.IsLower(this[next]) && !next.Equals(to);
                    if (!IsOpen(next) || around || cameFrom.ContainsKey(next) || blocked != null && blocked(next)) continue;
                    cameFrom[next] = current;
                    queue.Enqueue(next);
                }
            }

            var path = new List<Cell>();
            if (!cameFrom.ContainsKey(to)) return path;
            for (Cell cell = to; ; cell = cameFrom[cell])
            {
                path.Add(cell);
                if (cell.Equals(from)) break;
            }

            path.Reverse();
            return path;
        }
    }
}
