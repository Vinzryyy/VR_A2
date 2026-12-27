using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>
    /// In a browser every object is lit by a handful of lights only, and the walls of the whole tomb are one object.
    /// This cuts them into blocks of one cell, so each block gets the lights around it. Other platforms keep the whole.
    /// </summary>
    public sealed class ShellChunks : MonoBehaviour
    {
        private const float Tall = 4.6f;

        private void Awake()
        {
            if (!Platform.IsBrowser) return;
            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>().Where(f => f.name.StartsWith("Shell "))) Cut(filter);
        }

        private static void Cut(MeshFilter whole)
        {
            Mesh source = whole.sharedMesh;
            Vector3[] points = source.vertices, normals = source.normals;
            Vector4[] tangents = source.tangents;
            Vector2[] uv = source.uv;
            int[] triangles = source.triangles;
            var blocks = new Dictionary<(int, int, int), List<int>>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 middle = (points[triangles[i]] + points[triangles[i + 1]] + points[triangles[i + 2]]) / 3f;
                // Half a metre into the room, because walls stand exactly on the border of two cells.
                Vector3 inside = middle + normals[triangles[i]] * .5f;
                var key = (Mathf.RoundToInt(inside.x / TombGrid.Size), Mathf.RoundToInt(inside.z / TombGrid.Size), Mathf.FloorToInt(inside.y / Tall));
                if (!blocks.TryGetValue(key, out List<int> list)) blocks[key] = list = new List<int>();
                list.AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
            }

            var renderer = whole.GetComponent<MeshRenderer>();
            foreach (List<int> block in blocks.Values)
            {
                int[] used = block.Distinct().ToArray();
                Dictionary<int, int> place = used.Select((v, i) => (v, i)).ToDictionary(p => p.v, p => p.i);
                var mesh = new Mesh
                {
                    vertices = used.Select(v => points[v]).ToArray(), normals = used.Select(v => normals[v]).ToArray(),
                    tangents = used.Select(v => tangents[v]).ToArray(), uv = used.Select(v => uv[v]).ToArray(),
                    triangles = block.Select(v => place[v]).ToArray()
                };
                mesh.RecalculateBounds();
                var item = new GameObject(whole.name, typeof(MeshFilter), typeof(MeshRenderer));
                item.transform.SetParent(whole.transform, false);
                item.GetComponent<MeshFilter>().sharedMesh = mesh;
                var part = item.GetComponent<MeshRenderer>();
                part.sharedMaterial = renderer.sharedMaterial;
                part.shadowCastingMode = renderer.shadowCastingMode;
            }

            renderer.enabled = false;
        }
    }
}
