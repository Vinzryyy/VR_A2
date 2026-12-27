using System.Collections.Generic;
using System.Linq;
using Pharaoh.Core;
using Pharaoh.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pharaoh.EditorTools
{
    /// <summary>Turns the floor plan into walls, floors, ceilings and stone trims.</summary>
    public sealed class TombShell
    {
        private sealed class Surface
        {
            public readonly List<Vector3> Points = new(), Normals = new();
            public readonly List<Vector2> Uv = new();
            public readonly List<int> Triangles = new();
        }

        private const float Half = TombGrid.Size / 2f;

        private readonly TombMap _map;
        private readonly Dictionary<string, Surface> _surfaces = new();

        /// <summary>Middle of every wall at floor level, with the direction into the room.</summary>
        public List<(Vector3 foot, Vector3 normal, Cell cell)> Walls { get; } = new();

        public TombShell(TombMap map) => _map = map;

        public static float Height(char room) => room switch
        {
            'H' or 'P' => 13.8f,
            'S' => 9.2f,
            'T' => 6f,
            'A' or 'W' => 5.2f,
            TombMap.SealedDoor => 4.4f,
            '.' => 3.5f,
            _ => 4.2f
        };

        /// <summary>The sun falls through the ceiling here.</summary>
        public static readonly Cell Skylight = new(11, 7);
        private const float ShaftHeight = 5f;

        /// <summary>Tall walls are painted in rows of about this height.</summary>
        private const float PaintedRow = 4.6f;

        private static bool IsPainted(char room) => room is 'H' or 'S' or 'P' or 'A' or 'W';

        public void Build(Transform parent, TombMaterials materials)
        {
            foreach (Cell cell in _map.OpenCells()) AddCell(cell);
            foreach ((string material, Surface surface) in _surfaces.OrderBy(s => s.Key))
            {
                var mesh = new Mesh { name = material, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(surface.Points);
                mesh.SetNormals(surface.Normals);
                mesh.SetUVs(0, surface.Uv);
                mesh.SetTriangles(surface.Triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                mesh = AssetKit.Save(mesh, $"Art/Meshes/shell-{material}.asset");

                var item = new GameObject($"Shell {material}", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)) { isStatic = true };
                item.transform.SetParent(parent, false);
                item.GetComponent<MeshFilter>().sharedMesh = mesh;
                item.GetComponent<MeshCollider>().sharedMesh = mesh;
                var renderer = item.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = materials[material];
                renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
            }
        }

        private void AddCell(Cell cell)
        {
            char room = _map.Room(cell);
            float height = Height(room);
            Vector3 middle = TombGrid.ToWorld(cell);
            Vector3 x = Vector3.right * Half, z = Vector3.forward * Half, up = Vector3.up * height;
            Quad("floor", middle - x - z, middle + x - z, middle + x + z, middle - x + z, Vector3.up, p => new Vector2(p.x, p.z) / 4f);
            if (cell.Equals(Skylight)) AddShaft(middle, height);
            else Quad(IsPainted(room) ? "ceiling" : "wall", middle - x - z + up, middle + x - z + up, middle + x + z + up, middle - x + z + up, Vector3.down, p => new Vector2(p.x, p.z) / 4f);

            foreach (Cell direction in TombMap.Directions)
            {
                Cell next = cell + direction;
                var outward = new Vector3(direction.X, 0f, -direction.Row);
                Vector3 foot = middle + outward * Half;
                if (!_map.IsOpen(next))
                {
                    AddWall(foot, -outward, 0f, height, IsPainted(room), height);
                    Walls.Add((foot, -outward, cell));
                }
                else if (Height(_map.Room(next)) < height)
                {
                    AddWall(foot, -outward, Height(_map.Room(next)), height, IsPainted(room), height);
                }
            }
        }

        private void AddShaft(Vector3 middle, float height)
        {
            foreach (Cell direction in TombMap.Directions)
            {
                var outward = new Vector3(direction.X, 0f, -direction.Row);
                Vector3 along = Vector3.Cross(Vector3.up, outward) * Half, foot = middle + outward * Half + Vector3.up * height, rise = Vector3.up * ShaftHeight;
                Quad("stone", foot - along, foot + along, foot + along + rise, foot - along + rise, -outward, p => new Vector2(p.x + p.z, p.y) / 2f);
            }
        }

        private void AddWall(Vector3 foot, Vector3 normal, float bottom, float top, bool painted, float height)
        {
            Vector3 along = Vector3.Cross(Vector3.up, normal);
            Vector3 a = foot - along * Half + Vector3.up * bottom, b = foot + along * Half + Vector3.up * bottom, rise = Vector3.up * (top - bottom);
            // The painted texture fills the wall exactly once from floor to ceiling.
            float size = painted ? height / Mathf.Max(1f, Mathf.Round(height / PaintedRow)) : 4f;
            if (!painted) Quad("wall", a, b, b + rise, a + rise, normal, p => new Vector2(-Vector3.Dot(p, along), p.y) / size);
            for (float low = 0f; painted && low < height - .1f; low += size)
            {
                float from = Mathf.Max(bottom, low), to = Mathf.Min(top, low + size);
                if (to - from < .01f) continue;
                Vector3 down = Vector3.up * (from - bottom), high = Vector3.up * (to - bottom);
                Quad("relief", a + down, b + down, b + high, a + high, normal, p => new Vector2(-Vector3.Dot(p, along), p.y) / size);
                if (to < top - .1f) Trim(foot, normal, along, to - .16f, to + .16f, .16f);
            }

            if (bottom <= 0f) Trim(foot, normal, along, 0f, .34f, .09f);
            Trim(foot, normal, along, top - .30f, top, .13f);
        }

        /// <summary>A stone strip along a wall. It breaks the hard edge and catches the torch light.</summary>
        private void Trim(Vector3 foot, Vector3 normal, Vector3 along, float bottom, float top, float depth)
        {
            Vector3 a = foot - along * Half, b = foot + along * Half, low = Vector3.up * bottom, high = Vector3.up * top, d = normal * depth;
            Vector2 Front(Vector3 p) => new Vector2(-Vector3.Dot(p, along), p.y) / 2f;
            Vector2 Flat(Vector3 p) => new Vector2(Vector3.Dot(p, along), Vector3.Dot(p, normal)) / 2f;
            Quad("stone", a + low + d, b + low + d, b + high + d, a + high + d, normal, Front);
            Quad("stone", a + high, b + high, b + high + d, a + high + d, Vector3.up, Flat);
            Quad("stone", a + low, b + low, b + low + d, a + low + d, Vector3.down, Flat);
            Quad("stone", a + low, a + high, a + high + d, a + low + d, -along, p => new Vector2(Vector3.Dot(p, normal), p.y) / 2f);
            Quad("stone", b + low, b + high, b + high + d, b + low + d, along, p => new Vector2(Vector3.Dot(p, normal), p.y) / 2f);
        }

        private void Quad(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, System.Func<Vector3, Vector2> uv)
        {
            if (!_surfaces.TryGetValue(material, out Surface surface)) _surfaces[material] = surface = new Surface();
            int first = surface.Points.Count;
            foreach (Vector3 point in new[] { a, b, c, d })
            {
                surface.Points.Add(point);
                surface.Normals.Add(normal);
                surface.Uv.Add(uv(point));
            }

            bool front = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f;
            int[] order = front ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
            surface.Triangles.AddRange(order.Select(i => first + i));
        }
    }
}
