using System;
using System.Collections.Generic;
using System.Linq;
using Pharaoh.Core;
using Pharaoh.Game;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Pharaoh.EditorTools
{
    /// <summary>Menu "Pharaoh": builds the whole scene from the floor plan, and the Mac app.</summary>
    public static class TombBuilder
    {
        private const string ScenePath = AssetKit.Root + "Tomb.unity";

        private static TombProps _props;
        private static SkeletonFactory _skeletons;
        private static Transform _root;

        [MenuItem("Pharaoh/Rebuild the scene (overwrites Tomb.unity)")]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var materials = new TombMaterials();
            _props = new TombProps(materials);
            _skeletons = new SkeletonFactory(_props, Enumerable.Range(1, 4).Select(i => Clip($"rattle{i}")).ToArray());
            _root = new GameObject("Tomb").transform;
            var plan = AssetKit.Load<TextAsset>("Level/tomb.txt");
            var map = new TombMap(plan.text);

            var shell = new TombShell(map);
            shell.Build(_root, materials);
            PlaceTorches(shell);
            Guard storyteller = PlaceGuards();
            PlaceTreasures();
            PlacePedestals();
            StoneDoor hallDoor = PlaceDoor(new Cell(14, 7), 270f), gate = PlaceDoor(new Cell(17, 4), 180f);
            PlaceBarrels();
            PlacePlates(materials);
            PlaceStatues();
            PlaceFurniture();
            Portal portal = PlacePortal(materials);
            PlaceProbes();
            SetAtmosphere();
            CreateGame(plan, storyteller, hallDoor, gate, portal);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            ConfigureProject();
            AssetDatabase.SaveAssets();
            Debug.Log($"Pharaoh: scene ready, {_props.Flames.Count} flames, Anubis {TombProps.LoadMesh("Anubis").bounds.center}, mug {TombProps.LoadMesh("Mug").bounds.center}.");
        }

        [MenuItem("Pharaoh/Build the Mac app")]
        public static void BuildMac() => BuildPlayer("Builds/Mac/The Curse of Pharaoh.app", BuildOptions.None);

        /// <summary>Contains the automatic player that takes pictures.</summary>
        public static void BuildMacForTesting() => BuildPlayer("Builds/Test/Pharaoh.app", BuildOptions.Development);

        private static void BuildPlayer(string path, BuildOptions options)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = path, target = BuildTarget.StandaloneOSX, options = options
            });
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("The build failed, see the log.");
        }

        private static AudioClip Clip(string name) => AssetKit.Load<AudioClip>($"Art/Sounds/{name}.wav");
        private static Vector3 At(int x, int row, float dx = 0f, float dz = 0f, float y = 0f) => TombGrid.ToWorld(new Cell(x, row)) + new Vector3(dx, y, dz);

        private static void PlaceTorches(TombShell shell)
        {
            Transform group = TombProps.Group("Torches", _root, Vector3.zero);
            // These walls hold something else.
            var taken = new[] { At(2, 1), At(8, 1), At(17, 1), At(19, 7), At(6, 14), At(10, 12) };
            var lit = new List<Vector3>();
            foreach ((Vector3 foot, Vector3 normal, Cell cell) in shell.Walls)
            {
                Vector3 spot = foot + normal * .3f;
                if (cell.Equals(new Cell(14, 7)) || cell.Equals(new Cell(17, 4)) || taken.Any(t => Vector3.Distance(t, TombGrid.ToWorld(cell)) < .1f)) continue;
                if (lit.Any(l => Vector3.Distance(l, spot) < 7.2f)) continue;
                lit.Add(spot);
                _props.Torch(group, foot, normal, Clip("fire"));
            }
        }

        private static Guard PlaceGuards()
        {
            Transform g = TombProps.Group("Guards", _root, Vector3.zero);
            _skeletons.Create(g, "the left guard", At(4, 7, .9f, 1.45f), 270f, Pose.Stand, false, "To the left, sir.");
            _skeletons.Create(g, "the right guard", At(4, 7, .9f, -1.45f), 270f, Pose.Stand, false, "To the right, sir.");

            _props.Model("Crate", g, At(11, 7, -6.2f, 3.4f), 221f);
            Guard teller = _skeletons.Create(g, "the bone man", At(11, 7, -6.2f, 3.4f), 221f, Pose.Sit, false,
                "Ah, nothing like a warm cup of... whatever this is. After 300 years of lying in a tomb.",
                "You want out? Five pedestals, five riddles. The big door opens for nothing less.",
                "Two treasures lie north, where the blue fire burns. Three lie south, in the maze. Lose your way, and call the light.");

            Transform snack = TombProps.Group("Snack break", g, At(5, 4, 0f, 1.25f));
            _props.Model("Crate", snack, new Vector3(-.85f, 0f, 0f), 160f);
            _props.Model("Crate", snack, new Vector3(.85f, 0f, 0f), 200f);
            _skeletons.Create(snack, "Bob", new Vector3(-.85f, 0f, 0f), 160f, Pose.Sit, false, "Sigh. I didn't die for this twice.");
            _skeletons.Create(snack, "Steve", new Vector3(.85f, 0f, 0f), 200f, Pose.Sit, false, "At least we have snacks. These potion pots? Cursed, but weirdly delicious.");

            _skeletons.Create(g, "Gater", At(2, 1, -1.9f, -.6f), 68f, Pose.Kneel, true, "We dedicate our lives to you, the Azura Flame.");
            _skeletons.Create(g, "Billy", At(2, 1, 1.9f, -.6f), 292f, Pose.Kneel, true, "We dedicate our lives to you, the Azura Flame.");
            _skeletons.Create(g, "Luis", At(8, 1, -2.1f, .5f), 170f, Pose.Stand, false, "Another has come... drawn by greed, no doubt.");
            _skeletons.Create(g, "Peter", At(8, 1, 2.1f, .5f), 190f, Pose.Stand, false, "They never learn. All they think is that the path is theirs to claim.");
            _skeletons.Create(g, "Freya", At(2, 14, -.1f, -1.2f), 285f, Pose.Kneel, false, "Why did my friend die? Why? Because of me?");

            _skeletons.Create(g, "the guardian", At(4, 11, 1.4f), 270f, Pose.Stand, false, "Centuries pass, yet none have dared breach the final gate.");
            _skeletons.Create(g, "the guardian", At(8, 12, 1.4f), 270f, Pose.Stand, false, "Fools come seeking gold and glory, never knowing the price of trespass.");
            _skeletons.Create(g, "the guardian", At(8, 14, 0f, -1.3f), 0f, Pose.Stand, false, "Our vigil is unending. Bound by oath, by blood... by bone.");
            _skeletons.Create(g, "the guardian", At(10, 14, 0f, -1.3f), 0f, Pose.Stand, false, "This vessel still stirs. The seal weakens. The old magic trembles.");
            _skeletons.Create(g, "the guardian", At(1, 12, -1.4f), 90f, Pose.Stand, false, "Then we remain, until the last breath of the world. For none shall claim what lies beyond.");

            _props.Model("Crate", g, At(19, 11, .9f, .9f), 225f);
            _skeletons.Create(g, "Boz", At(19, 11, .9f, .9f), 225f, Pose.Sit, false,
                "Nine barrels stand before you, but only one holds the key.",
                "What is a heart weighed against? The jackal wrote it down.");
            return teller;
        }

        private static void PlaceTreasures()
        {
            Transform group = TombProps.Group("Treasures", _root, Vector3.zero);
            Treasure(group, TreasureKind.Flame, "Brazier", "azure flame", At(2, 1, 0f, .7f), 180f);
            Treasure(group, TreasureKind.Web, "Web", "golden web", At(8, 1, 0f, .7f), 180f);
            Treasure(group, TreasureKind.Mirror, "Mirror", "golden mirror", At(6, 14, 0f, -.9f), 0f);
            Treasure(group, TreasureKind.Osiris, "Osiris", "golden Osiris", At(10, 12, 0f, .9f), 180f);
            Treasure(group, TreasureKind.Rose, "Vase", "rose in its golden vase", At(1, 14, -.9f, -.9f), 45f);
        }

        private static void Treasure(Transform group, TreasureKind kind, string model, string title, Vector3 position, float yaw)
        {
            Transform plinth = _props.Model("Pedestal", group, position, yaw);
            plinth.localScale = new Vector3(.9f, .72f, .9f);
            Transform home = TombProps.Group($"Home of the {title}", group, position + Vector3.up * .735f, yaw);
            Transform item = TombProps.Group(title, home, Vector3.zero);
            Transform look = _props.Model(model, item, Vector3.zero, 0f, 1f, false);
            if (kind == TreasureKind.Flame) _props.Fire(look, new Vector3(0f, .28f, 0f), .62f, true, 6f);
            else TombProps.PointLight(home, new Vector3(0f, .9f, .75f), new Color(1f, .80f, .50f), 1.5f, 3.2f);
            Bounds bounds = TombProps.LoadMesh(model).bounds;
            BoxCollider touch = TombProps.FitBox(item.gameObject, bounds);
            touch.size = Vector3.Max(touch.size, new Vector3(.34f, 0f, .34f));
            AssetKit.Set(item.gameObject.AddComponent<Treasure>(), ("kind", kind), ("title", title), ("touch", touch));
        }

        private static void PlacePedestals()
        {
            Transform group = TombProps.Group("Pedestals", _root, At(11, 7));
            (TreasureKind, string)[] riddles =
            {
                (TreasureKind.Rose, "\"The golden vase held a single rose, its brilliance reflecting the flower's delicate beauty.\""),
                (TreasureKind.Flame, "\"The turquoise blaze flickered, its touch a paradox of frost and fire, cold yet consuming.\""),
                (TreasureKind.Osiris, "\"The statue stood tall, its golden figure embodying the divine presence of the God of the Dead.\""),
                (TreasureKind.Mirror, "\"He saw himself in the radiant glass, its surface gleaming like a treasure.\""),
                (TreasureKind.Web, "\"Its web was a masterpiece, each strand glinting with the brilliance of spun gold.\"")
            };
            // Osiris stands in the middle, the others half way between the lines people walk on.
            Vector3[] places = { new(1.9f, 0f, 5.9f), new(5.8f, 0f, 2.3f), Vector3.zero, new(5.8f, 0f, -2.3f), new(1.9f, 0f, -5.9f) };
            for (int i = 0; i < riddles.Length; i++)
            {
                Vector3 place = places[i];
                Transform item = _props.Model("Pedestal", group, place, Quaternion.LookRotation(new Vector3(-7f, 0f, 0f) - place).eulerAngles.y);
                Transform top = TombProps.Group("Top", item, new Vector3(0f, 1.013f, 0f));
                Light glow = TombProps.PointLight(item, new Vector3(0f, 1.7f, .45f), new Color(1f, .78f, .42f), 0f, 4.5f);
                Renderer halo = _props.Glow("glow-gold", item, new Vector3(0f, 1.35f, -.1f), 0f);
                AssetKit.Set(item.gameObject.AddComponent<Pedestal>(), ("answer", riddles[i].Item1), ("riddle", riddles[i].Item2), ("top", top), ("glow", glow), ("halo", halo));
            }
        }

        private static StoneDoor PlaceDoor(Cell cell, float yaw)
        {
            Transform frame = TombProps.Group($"Door {cell}", _root, TombGrid.ToWorld(cell), yaw);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject jamb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                jamb.name = "Jamb";
                jamb.transform.SetParent(frame, false);
                jamb.transform.localPosition = new Vector3(side * 1.9f, 2.2f, 0f);
                jamb.transform.localScale = new Vector3(.24f, 4.4f, .9f);
                jamb.GetComponent<Renderer>().sharedMaterial = AssetKit.Load<Material>("Art/Materials/stone.mat");
            }

            Transform slab = _props.Model("Door", frame, Vector3.zero);
            ParticleSystem dust = _props.Dust("Door dust", frame, new Vector3(0f, .2f, .5f), new Vector3(3.6f, .3f, .8f), 70f, 1.1f, .10f, 2.6f, false);
            AudioSource rumble = TombProps.Sound(frame, Clip("door"), 1f, 40f, false);
            var door = slab.gameObject.AddComponent<StoneDoor>();
            AssetKit.Set(door, ("dust", dust), ("rumble", rumble));
            return door;
        }

        private static void PlaceBarrels()
        {
            Transform group = TombProps.Group("Barrels", _root, At(17, 12, 0f, -1.2f));
            Sign[] signs = { Sign.Eye, Sign.Cobra, Sign.Water, Sign.Ibis, Sign.Horizon, Sign.Crook, Sign.Scarab, Sign.Feather, Sign.Seated };
            for (int i = 0; i < signs.Length; i++)
            {
                Transform barrel = _props.Model("Barrel", group, new Vector3((i % 3 - 1) * 3.1f, 0f, (1 - i / 3) * 2.4f));
                _props.SignPlate(signs[i], barrel, new Vector3(0f, .46f, .368f), Quaternion.identity, .36f);
                ParticleSystem dust = _props.Dust("Barrel dust", barrel, new Vector3(0f, .5f, .4f), new Vector3(.7f, .4f, .7f), 40f, .6f, .12f, 1.6f, false);
                AssetKit.Set(barrel.gameObject.AddComponent<Barrel>(), ("sign", signs[i]), ("dust", dust));
            }
        }

        private static void PlacePlates(TombMaterials materials)
        {
            Transform group = TombProps.Group("Plates", _root, At(17, 7, 0f, 3.6f));
            Sign[] signs = { Sign.Eye, Sign.Crook, Sign.Ankh, Sign.Horizon, Sign.Cobra };
            for (int i = 0; i < signs.Length; i++)
            {
                Transform item = TombProps.Group($"Plate {signs[i]}", group, new Vector3((i - 2) * 2.7f, 0f, 0f));
                GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "Slab";
                slab.transform.SetParent(item, false);
                slab.transform.localScale = new Vector3(1.25f, .18f, 1.25f);
                slab.GetComponent<Renderer>().sharedMaterial = materials["basalt"];
                Transform moving = TombProps.Group("Moving", item, Vector3.zero);
                slab.transform.SetParent(moving, true);
                _props.SignPlate(signs[i], moving, new Vector3(0f, .094f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.forward), .95f);
                Transform scarab = _props.Model("Scarab", moving, new Vector3(0f, .092f, 0f), 0f, 1.25f, false);
                scarab.gameObject.SetActive(false);
                AssetKit.Set(item.gameObject.AddComponent<PressurePlate>(), ("sign", signs[i]), ("plate", moving), ("scarab", scarab.gameObject));
            }
        }

        private static void PlaceStatues()
        {
            Transform group = TombProps.Group("Statues", _root, Vector3.zero);
            Transform great = _props.Model("Anubis", group, At(19, 7, .7f), 270f, 1.45f);
            AssetKit.Set(great.gameObject.AddComponent<Inscription>(), ("text",
                "Anubis, protector of the dead, weighs the heart of every soul against a feather. Only the pure of heart are given the sign of eternal life."));
            TombProps.PointLight(great, new Vector3(0f, .5f, 1.6f), new Color(1f, .62f, .30f), 3.2f, 6f);
            foreach ((int x, int row, float yaw) in new[] { (15, 5, 135f), (19, 5, 225f), (15, 9, 45f), (19, 9, 315f), (15, 1, 135f), (19, 1, 225f) })
                _props.Model("Anubis", group, At(x, row, x == 15 ? -.7f : .7f, row is 5 or 1 ? .7f : -.7f), yaw, .95f);
            foreach (Vector3 place in new[]
            {
                At(11, 7, -2f, 6.3f), At(11, 7, -2f, -6.3f), At(11, 7, 8.6f, 5.9f), At(11, 7, 8.6f, -5.9f),
                At(17, 7, -5.9f, -6f), At(17, 7, 5.9f, -6f), At(17, 1, -3.6f, .5f), At(17, 1, 3.6f, .5f),
                At(19, 7, .5f, 3.1f), At(19, 7, .5f, -3.1f), At(17, 7, -5.8f, 2.1f), At(17, 7, -5.8f, -2.1f), At(17, 5, -3f, 1.1f), At(17, 5, 3f, 1.1f), At(17, 11, -6f, 1.2f), At(17, 11, 5.6f, -5.5f)
            })
            {
                Transform bowl = _props.Model("Brazier", group, place, 0f, 2.5f);
                _props.Fire(bowl, new Vector3(0f, .29f, 0f), .50f, false, 14f);
            }

            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    _props.Model("Pillar", group, At(11, 7, x * 6.7f, z * 6.9f), 0f, 1.04f);
        }

        private static void PlaceFurniture()
        {
            Transform group = TombProps.Group("Furniture", _root, Vector3.zero);
            void Coffin(Vector3 place, float yaw)
            {
                Transform box = _props.Model("Coffin", group, place, yaw);
                Transform lid = _props.Model("CoffinLid", box, new Vector3(.34f, -.02f, .10f), 11f, 1f, false);
                lid.localRotation = Quaternion.Euler(0f, 11f, -7f);
            }

            Coffin(At(1, 7, -.2f, 1.25f), 90f);
            Coffin(At(12, 5, 1.0f, 1.1f), 90f);
            Coffin(At(12, 9, 1.0f, -1.1f), 90f);
            foreach ((int x, int row, float dx, float dz, string model, float scale) in new[]
            {
                (1, 7, -1.4f, -1.35f, "Jar", 1f), (1, 7, -.7f, -1.45f, "Jar", .7f), (2, 7, 1.2f, -1.4f, "Crate", .9f),
                (8, 4, 1.3f, -1.3f, "Jar", 1.05f), (8, 4, .6f, -1.4f, "Jar", .75f), (2, 4, -1.4f, 1.3f, "Crate", 1f), (2, 4, -1.4f, .4f, "Jar", .8f),
                (9, 9, -.9f, .9f, "Jar", 1.2f), (9, 9, -.2f, -1.4f, "Jar", .8f), (13, 9, 1.3f, 1.2f, "Jar", 1f), (13, 5, 1.3f, -1.2f, "Jar", 1.1f),
                (2, 10, -1.4f, 1.35f, "Crate", 1f), (6, 10, .3f, 1.4f, "Jar", 1f), (6, 10, 1f, 1.45f, "Jar", .7f), (3, 14, .5f, 1.4f, "Jar", .9f),
                (5, 12, 0f, 1.4f, "Crate", .95f), (15, 13, -1.3f, -1.3f, "Crate", 1f), (15, 13, -1.3f, -.4f, "Crate", .85f), (19, 13, 1.3f, -1.3f, "Jar", 1.1f), (9, 2, 1.3f, -1.3f, "Jar", 1f)
            }) _props.Model(model, group, At(x, row, dx, dz), (dx * 73f + dz * 41f) % 40f, scale);
        }

        private static Portal PlacePortal(TombMaterials materials)
        {
            Transform frame = TombProps.Group("Portal frame", _root, At(17, 1, 0f, .7f), 180f);
            Transform ring = _props.Ring(frame, new Vector3(0f, 1.85f, 0f), 1.62f, .16f);
            FitTrigger(ring);
            Transform heart = TombProps.Group("Portal", frame, new Vector3(0f, 1.85f, 0f));
            Transform disc = TombProps.Group("Disc", heart, Vector3.zero, 180f);
            disc.localScale = Vector3.one * 3.24f;
            disc.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var look = disc.gameObject.AddComponent<MeshRenderer>();
            look.sharedMaterial = materials["portal"];
            look.shadowCastingMode = ShadowCastingMode.Off;
            _props.Glow("glow-azure", heart, new Vector3(0f, 0f, .2f), 6.5f);
            TombProps.PointLight(heart, new Vector3(0f, 0f, 1.3f), new Color(.35f, .75f, 1f), 9f, 13f);
            TombProps.Sound(heart, Clip("portal"), .7f, 16f);
            var trigger = heart.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2.2f, 3f, .7f);
            return heart.gameObject.AddComponent<Portal>();
        }

        private static void FitTrigger(Transform ring)
        {
            // Two posts keep the explorer from walking through the ring itself.
            for (int side = -1; side <= 1; side += 2)
            {
                var post = ring.gameObject.AddComponent<BoxCollider>();
                post.center = new Vector3(side * 1.62f, 0f, 0f);
                post.size = new Vector3(.34f, 3.6f, .34f);
            }
        }

        private static void PlaceProbes()
        {
            Transform group = TombProps.Group("Reflections", _root, Vector3.zero);
            foreach ((Vector3 place, Vector3 size) in new[]
            {
                (At(11, 7, 0f, 0f, 2.4f), new Vector3(20f, 5.2f, 20f)), (At(17, 7, 0f, 0f, 2.4f), new Vector3(20f, 5.2f, 20f)),
                (At(17, 2, 0f, -1f, 2.4f), new Vector3(20f, 5.2f, 12f)), (At(17, 12, 0f, 1.5f, 2f), new Vector3(20f, 4.2f, 12f)),
                (At(2, 1, 0f, -2f, 2f), new Vector3(12f, 4.2f, 8f)), (At(8, 1, 0f, -2f, 2f), new Vector3(12f, 4.2f, 8f)),
                (At(6, 13, 0f, 0f, 1.8f), new Vector3(4f, 3.5f, 14f)), (At(10, 13, 0f, 0f, 1.8f), new Vector3(4f, 3.5f, 12f)),
                (At(1, 14, 1f, 1f, 1.8f), new Vector3(10f, 3.5f, 8f)), (At(4, 7, 0f, 0f, 1.8f), new Vector3(30f, 3.5f, 4f))
            })
            {
                var probe = TombProps.Group("Probe", group, place).gameObject.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Realtime;
                probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.resolution = 128;
                probe.size = size;
                probe.boxProjection = true;
                probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
                probe.backgroundColor = Color.black;
                probe.farClipPlane = 30f;
            }
        }

        private static void SetAtmosphere()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.17f, .16f, .19f);
            RenderSettings.ambientEquatorColor = new Color(.19f, .155f, .135f);
            RenderSettings.ambientGroundColor = new Color(.20f, .145f, .10f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .024f;
            RenderSettings.fogColor = new Color(.075f, .046f, .028f);

            string path = AssetKit.Root + "Art/Look.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(.55f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(.66f);
            var grade = profile.Add<ColorAdjustments>();
            grade.postExposure.Override(.7f);
            grade.contrast.Override(9f);
            grade.saturation.Override(4f);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(.30f);
            vignette.smoothness.Override(.55f);
            var grain = profile.Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(.18f);
            foreach (VolumeComponent part in profile.components)
            {
                part.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(part, profile);
            }

            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static void CreateGame(TextAsset plan, Guard storyteller, StoneDoor hallDoor, StoneDoor gate, Portal portal)
        {
            Transform player = TombProps.Group("Explorer", null, At(1, 7), 90f);
            player.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            var body = player.gameObject.AddComponent<CharacterController>();
            (body.height, body.radius, body.center, body.stepOffset) = (1.75f, .3f, new Vector3(0f, .9f, 0f), .3f);
            Transform head = TombProps.Group("Head", player, new Vector3(0f, 1.62f, 0f));
            var camera = head.gameObject.AddComponent<Camera>();
            head.gameObject.tag = "MainCamera";
            head.gameObject.AddComponent<AudioListener>();
            (camera.fieldOfView, camera.nearClipPlane, camera.farClipPlane) = (66f, .05f, 90f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            UniversalAdditionalCameraData view = camera.GetUniversalAdditionalCameraData();
            view.renderPostProcessing = true;
            view.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            Transform lantern = TombProps.Group("Lantern", player, new Vector3(0f, 1.5f, 0f));
            TombProps.PointLight(lantern, new Vector3(.1f, .45f, -.25f), new Color(1f, .82f, .62f), 1.5f, 8.5f);
            Transform grip = TombProps.Group("Grip", head, new Vector3(.27f, -.31f, .60f), 168f);
            _props.Dust("Air dust", head, new Vector3(0f, 0f, 3f), new Vector3(9f, 4f, 9f), 34f, .022f, .5f, 9f, true);

            var explorer = player.gameObject.AddComponent<Explorer>();
            AssetKit.Set(explorer, ("head", head), ("lantern", lantern));
            var hands = player.gameObject.AddComponent<Hands>();
            AssetKit.Set(hands, ("grip", grip));
            var interactor = player.gameObject.AddComponent<Interactor>();
            AssetKit.Set(interactor, ("head", head), ("hands", hands));

            var root = new GameObject("Game");
            var lights = root.AddComponent<TorchLights>();
            AssetKit.Set(lights, ("lights", _props.Flames), ("viewer", head));

            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetKit.Load<ThemeStyleSheet>("UI/Pharaoh.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = .5f;
            var document = root.AddComponent<UIDocument>();
            document.panelSettings = AssetKit.Save(panel, "UI/Panel.asset");
            document.visualTreeAsset = AssetKit.Load<VisualTreeAsset>("UI/Pharaoh.uxml");
            var hud = root.AddComponent<Hud>();
            AssetKit.Set(hud, ("document", document));

            var effects = root.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            var ambience = root.AddComponent<AudioSource>();
            (ambience.clip, ambience.loop, ambience.volume) = (Clip("ambience"), true, .42f);
            var sounds = root.AddComponent<TombSounds>();
            AssetKit.Set(sounds, ("source", effects), ("steps", Enumerable.Range(1, 5).Select(i => Clip($"step{i}")).ToArray()));
            foreach (string name in new[] { "take", "place", "wrong", "wood", "reveal" }) AssetKit.Set(sounds, (name, Clip(name)));

            Transform guide = TombProps.Group("Guiding light", null, At(2, 7, 0f, 0f, 1.5f));
            _props.Glow("guide", guide, Vector3.zero, .55f);
            _props.Glow("glow-gold", guide, Vector3.zero, 1.8f);
            TombProps.PointLight(guide, Vector3.zero, new Color(1f, .86f, .56f), 3.4f, 8f);

            Transform titleView = TombProps.Group("Title view", null, At(8, 7, 3.2f, -2.6f, 1.7f), 78f);
            Transform Mark(string name, Vector3 place) => TombProps.Group(name, _root, place);
            var game = root.AddComponent<TombGame>();
            AssetKit.Set(game, ("plan", plan), ("explorer", explorer), ("interactor", interactor), ("hands", hands), ("hud", hud), ("sounds", sounds),
                ("guide", guide.gameObject.AddComponent<GuideLight>()), ("hallDoor", hallDoor), ("gate", gate), ("portal", portal), ("storyteller", storyteller),
                ("hall", Mark("Hall", At(10, 7))), ("barrelRoom", Mark("Barrel room", At(17, 11))), ("plateRoom", Mark("Plate room", At(17, 7))), ("titleView", titleView));
            root.AddComponent<DevAutoplay>();
        }

        private static void ConfigureProject()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            renderer.renderingMode = RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(renderer);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 26f;
            pipeline.supportsHDR = true;
            using (var serialized = new SerializedObject(pipeline))
            {
                serialized.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1;
                serialized.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
                serialized.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
                serialized.FindProperty("m_SoftShadowsSupported").boolValue = true;
                serialized.FindProperty("m_ReflectionProbeBlending").boolValue = true;
                serialized.FindProperty("m_ReflectionProbeBoxProjection").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(pipeline);
            PlayerSettings.productName = "The Curse of Pharaoh";
            PlayerSettings.companyName = "Vinzryyy";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
        }
    }
}
