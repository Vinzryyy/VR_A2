using System.Collections.Generic;
using System.Linq;
using Pharaoh.Core;
using Pharaoh.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pharaoh.EditorTools
{
    /// <summary>Places models, lights, signs and particles.</summary>
    public sealed class TombProps
    {
        private readonly TombMaterials _materials;
        private readonly Mesh _quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

        public List<Light> Flames { get; } = new();

        public TombProps(TombMaterials materials) => _materials = materials;

        public static Mesh LoadMesh(string name) =>
            AssetDatabase.LoadAllAssetsAtPath($"{AssetKit.Root}Art/Models/{name}.fbx").OfType<Mesh>().Single();

        public static Transform Group(string name, Transform parent, Vector3 position, float yaw = 0f)
        {
            Transform item = new GameObject(name).transform;
            item.SetParent(parent, false);
            item.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return item;
        }

        public Transform Model(string model, Transform parent, Vector3 position, float yaw = 0f, float scale = 1f, bool solid = true)
        {
            Transform item = Group(model, parent, position, yaw);
            item.localScale = Vector3.one * scale;
            Mesh mesh = LoadMesh(model);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterials = _materials.For(model);
            if (solid) FitBox(item.gameObject, mesh.bounds);
            return item;
        }

        public static BoxCollider FitBox(GameObject item, Bounds bounds)
        {
            var box = item.AddComponent<BoxCollider>();
            (box.center, box.size) = (bounds.center, bounds.size);
            return box;
        }

        /// <summary>A stone block whose texture keeps its real size, unlike a stretched cube.</summary>
        public Transform Block(string name, Transform parent, Vector3 middle, Vector3 size, string material = "stone")
        {
            Transform item = Group(name, parent, middle);
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            foreach (Vector3 n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Vector3 u = n.y != 0f ? Vector3.right : Vector3.Cross(Vector3.up, n), w = Vector3.Cross(n, u);
                int first = points.Count;
                foreach ((float a, float b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                {
                    Vector3 p = Vector3.Scale(n + u * a + w * b, size * .5f);
                    points.Add(p);
                    normals.Add(n);
                    uv.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, w)) / 2f);
                }

                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh = AssetKit.Save(mesh, $"Art/Meshes/block-{size.x * 100f:0}-{size.y * 100f:0}-{size.z * 100f:0}.asset");
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _materials[material];
            item.gameObject.AddComponent<BoxCollider>().size = size;
            return item;
        }

        /// <summary>A cone of visible light that hangs down from <paramref name="top"/>.</summary>
        public Renderer Shaft(Transform parent, Vector3 top, float length, float narrow, float wide)
        {
            const int around = 64;
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= around; i++)
            {
                float angle = i * 2f * Mathf.PI / around;
                var out_ = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                foreach (int end in new[] { 0, 1 })
                {
                    points.Add(out_ * (end == 0 ? wide : narrow) + Vector3.down * (end == 0 ? length : 0f));
                    normals.Add(out_);
                    uv.Add(new Vector2(i / (float)around, end));
                }

                if (i < around) triangles.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 1, i * 2 + 3, i * 2 + 2 });
            }

            var mesh = new Mesh { name = "shaft" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            Transform item = Group("Light shaft", parent, top);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetKit.Save(mesh, "Art/Meshes/light-shaft.asset");
            var renderer = item.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _materials["shaft"];
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>A flat glowing quad that looks down, for the sky above a shaft.</summary>
        public void Sky(Transform parent, Vector3 position, float size)
        {
            Transform item = Group("Sky", parent, position);
            item.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            item.localScale = Vector3.one * size;
            Effect(item, "sky");
        }

        public Renderer Glow(string material, Transform parent, Vector3 position, float size)
        {
            Transform item = Group(material, parent, position);
            item.localScale = Vector3.one * size;
            return Effect(item, material);
        }

        private Renderer Effect(Transform item, string material)
        {
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = _quad;
            var renderer = item.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _materials[material];
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        public static Light PointLight(Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var light = Group("Light", parent, position).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            (light.color, light.intensity, light.range) = (color, intensity, range);
            light.shadowStrength = .92f;
            light.shadowBias = .02f;
            light.shadowNormalBias = .25f;
            light.shadowNearPlane = .16f;
            return light;
        }

        /// <summary>A flame with its light and its haze. <paramref name="position"/> is where it burns.</summary>
        public void Fire(Transform parent, Vector3 position, float size, bool azure, float intensity, bool flickers = true, float range = 14f)
        {
            Transform flame = Group("Flame", parent, position + Vector3.up * (size * .44f));
            flame.localScale = new Vector3(size * .62f, size, 1f);
            Effect(flame, azure ? "azure" : "flame");
            Glow(azure ? "glow-azure" : "glow", parent, position + Vector3.up * (size * .3f), size * 4.6f);
            Color color = azure ? new Color(.22f, .78f, 1f) : new Color(1f, .70f, .42f);
            Light light = PointLight(parent, position + Vector3.up * (size * .55f), color, intensity, range);
            if (flickers) Flames.Add(light);
        }

        public void Torch(Transform parent, Vector3 foot, Vector3 normal, AudioClip crackle)
        {
            Transform torch = Model("Torch", parent, foot + Vector3.up * 1.75f, Quaternion.LookRotation(normal).eulerAngles.y, 1f, false);
            torch.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Fire(torch, new Vector3(0f, .27f, .30f), .52f, false, 9f);
            Sound(torch, crackle, .32f, 6f);
        }

        public static AudioSource Sound(Transform parent, AudioClip clip, float volume, float reach, bool loop = true)
        {
            var source = parent.gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = source.playOnAwake = loop;
            source.volume = volume;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = .8f;
            source.maxDistance = reach;
            source.dopplerLevel = 0f;
            return source;
        }

        public Transform SignPlate(Sign sign, Transform parent, Vector3 position, Quaternion rotation, float size)
        {
            Transform item = Group($"Sign {sign}", parent, position);
            item.localRotation = rotation;
            item.localScale = Vector3.one * size;
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = SignMesh(sign);
            var renderer = item.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _materials["sign"];
            item.gameObject.AddComponent<SignMark>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return item;
        }

        /// <summary>A square that faces +z and shows one cell of the sign texture.</summary>
        private static Mesh SignMesh(Sign sign)
        {
            float left = (int)sign % 4 / 4f, bottom = 1f - ((int)sign / 4 + 1) / 3f, right = left + .25f, top = bottom + 1f / 3f;
            var mesh = new Mesh
            {
                name = $"sign-{sign}",
                vertices = new[] { new Vector3(.5f, -.5f), new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) },
                uv = new[] { new Vector2(left, bottom), new Vector2(right, bottom), new Vector2(right, top), new Vector2(left, top) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (mesh.normals[0].z < 0f) mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            return AssetKit.Save(mesh, $"Art/Meshes/sign-{sign}.asset");
        }

        public ParticleSystem Dust(string name, Transform parent, Vector3 position, Vector3 box, float rate, float size, float alpha, float life, bool always)
        {
            var dust = Group(name, parent, position).gameObject.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = dust.main;
            main.loop = main.playOnAwake = main.prewarm = always;
            main.duration = always ? life : 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * .4f, size);
            main.startColor = new Color(1f, .78f, .5f, alpha);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 700;
            if (name == "Door dust") main.loop = true;
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            ParticleSystem.NoiseModule noise = dust.noise;
            noise.enabled = true;
            noise.strength = always ? .12f : .5f;
            noise.frequency = .35f;
            ParticleSystem.ColorOverLifetimeModule fade = dust.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .3f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = _materials["dust"];
            return dust;
        }

        /// <summary>One fifth of the round seal. Every wedge points to +z and shows its own part of the picture.</summary>
        public static Mesh WedgeMesh(int piece, float radius, float thickness)
        {
            const int arc = 14;
            const float gap = .012f;
            float half = Mathf.PI / TombProgress.PieceCount, turn = piece * half * 2f;
            var rim = new List<Vector2> { new(0f, gap / Mathf.Sin(half)) };
            for (int i = 0; i <= arc; i++)
            {
                float a = Mathf.Lerp(-half + gap / radius, half - gap / radius, i / (float)arc);
                rim.Add(new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius);
            }

            Vector2 Picture(Vector2 p)
            {
                var turned = new Vector2(p.x * Mathf.Cos(turn) + p.y * Mathf.Sin(turn), -p.x * Mathf.Sin(turn) + p.y * Mathf.Cos(turn));
                return turned / (radius * 2f) * .985f + Vector2.one * .5f;
            }

            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            foreach (Vector2 p in rim)
            {
                points.Add(new Vector3(p.x, thickness, p.y));
                uv.Add(Picture(p));
            }

            for (int i = 1; i < rim.Count - 1; i++) triangles.AddRange(new[] { 0, i, i + 1 });
            for (int i = 0; i < rim.Count; i++)
            {
                Vector2 a = rim[i], b = rim[(i + 1) % rim.Count];
                int first = points.Count;
                points.AddRange(new[] { new Vector3(a.x, thickness, a.y), new Vector3(b.x, thickness, b.y), new Vector3(b.x, 0f, b.y), new Vector3(a.x, 0f, a.y) });
                uv.AddRange(new[] { Picture(a), Picture(b), Picture(b * .97f), Picture(a * .97f) });
                triangles.AddRange(new[] { first, first + 2, first + 1, first, first + 3, first + 2 });
            }

            var mesh = new Mesh { name = $"wedge-{piece}" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return AssetKit.Save(mesh, $"Art/Meshes/wedge-{piece}.asset");
        }

        public Transform Ring(Transform parent, Vector3 position, float radius, float thickness)
        {
            const int around = 48, tube = 12;
            var points = new Vector3[(around + 1) * (tube + 1)];
            var uv = new Vector2[points.Length];
            var triangles = new List<int>();
            for (int i = 0; i <= around; i++)
            {
                for (int j = 0; j <= tube; j++)
                {
                    float a = i * Mathf.PI * 2f / around, b = j * Mathf.PI * 2f / tube, r = radius + Mathf.Cos(b) * thickness;
                    int at = i * (tube + 1) + j;
                    points[at] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Mathf.Sin(b) * thickness);
                    uv[at] = new Vector2(i * 10f / around, j / (float)tube);
                    if (i == around || j == tube) continue;
                    int next = at + tube + 1;
                    triangles.AddRange(new[] { at, next, at + 1, at + 1, next, next + 1 });
                }
            }

            var mesh = new Mesh { name = "ring", vertices = points, uv = uv, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Transform item = Group("Ring", parent, position);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetKit.Save(mesh, "Art/Meshes/ring.asset");
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _materials["gold"];
            return item;
        }
    }
}
