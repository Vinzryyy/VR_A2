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
        public void Fire(Transform parent, Vector3 position, float size, bool azure, float intensity)
        {
            Transform flame = Group("Flame", parent, position + Vector3.up * (size * .44f));
            flame.localScale = new Vector3(size * .62f, size, 1f);
            Effect(flame, azure ? "azure" : "flame");
            Glow(azure ? "glow-azure" : "glow", parent, position + Vector3.up * (size * .3f), size * 4.6f);
            Color color = azure ? new Color(.22f, .78f, 1f) : new Color(1f, .70f, .42f);
            Flames.Add(PointLight(parent, position + Vector3.up * (size * .55f), color, intensity, 14f));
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
