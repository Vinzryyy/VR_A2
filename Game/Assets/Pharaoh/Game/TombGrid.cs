using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Converts between cells of the floor plan and metres. North on the plan is +z.</summary>
    public static class TombGrid
    {
        public const float Size = 4f;

        public static Vector3 ToWorld(Cell cell) => new(cell.X * Size, 0f, -cell.Row * Size);
        public static Cell ToCell(Vector3 position) => new(Mathf.RoundToInt(position.x / Size), Mathf.RoundToInt(-position.z / Size));
    }
}
