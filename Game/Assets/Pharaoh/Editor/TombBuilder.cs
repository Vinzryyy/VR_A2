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
            _root.gameObject.AddComponent<ShellChunks>();
            PlaceTorches(shell);
            Guard storyteller = PlaceGuards();
            PuzzleRoom[] rooms = new PuzzleFactory(_props, materials, _root, plan).Create();
            SealTable table = PlaceTable(materials);
            StoneDoor sealedDoor = PlaceDoor(new Cell(14, 7), 270f);
            PlaceStatues();
            GreatHall greatHall = PlaceGrandeur();
            PlaceFurniture();
            Portal portal = PlacePortal(materials);
            PlaceProbes();
            SetAtmosphere();
            CreateGame(plan, rooms, table, storyteller, sealedDoor, portal, greatHall);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            ConfigureProject();
            AssetDatabase.SaveAssets();
            Debug.Log($"Pharaoh: scene ready, {_props.Flames.Count} flames, Anubis {TombProps.LoadMesh("Anubis").bounds.center}, mug {TombProps.LoadMesh("Mug").bounds.center}.");
        }

        [MenuItem("Pharaoh/Build the Mac app")]
        public static void BuildMac() => BuildPlayer("Builds/Mac/The Curse of Pharaoh.app", BuildOptions.None);

        [MenuItem("Pharaoh/Build the Windows version")]
        public static void BuildWindows()
        {
            // Laptops have many screen sizes, so on Windows the game fills the screen.
            FullScreenMode before = PlayerSettings.fullScreenMode;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            try
            {
                BuildPlayer("Builds/Windows/The Curse of Pharaoh/The Curse of Pharaoh.exe", BuildOptions.None, BuildTarget.StandaloneWindows64);
            }
            finally
            {
                PlayerSettings.fullScreenMode = before;
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Pharaoh/Build the web page")]
        public static void BuildWeb() => BuildPage("Builds/Web", BuildOptions.None);

        /// <summary>Plays itself when the address ends in ?auto.</summary>
        public static void BuildWebForTesting() => BuildPage("Builds/WebTest", BuildOptions.Development);

        private static void BuildPage(string folder, BuildOptions options)
        {
            PlayerSettings.WebGL.template = "PROJECT:Pharaoh";
            // Works on hosts that know nothing about compressed files, such as GitHub Pages.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.nameFilesAsHashes = options == BuildOptions.None;
            PlayerSettings.WebGL.initialMemorySize = 256;
            BuildPlayer(folder, options, BuildTarget.WebGL);
        }

        /// <summary>Contains the automatic player that takes pictures.</summary>
        public static void BuildMacForTesting() => BuildPlayer("Builds/Test/Pharaoh.app", BuildOptions.Development);

        private static void BuildPlayer(string path, BuildOptions options, BuildTarget target = BuildTarget.StandaloneOSX)
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = path, target = target, options = options
            });
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("The build failed, see the log.");
        }

        private static AudioClip Clip(string name) => AssetKit.Load<AudioClip>($"Art/Sounds/{name}.wav");
        private static Vector3 At(int x, int row, float dx = 0f, float dz = 0f, float y = 0f) => TombGrid.ToWorld(new Cell(x, row)) + new Vector3(dx, y, dz);

        private static void PlaceTorches(TombShell shell)
        {
            Transform group = TombProps.Group("Torches", _root, Vector3.zero);
            // These walls hold something else.
            var taken = new[] { At(7, 1), At(10, 1), At(17, 1), At(19, 2), At(19, 7) };
            var lit = new List<Vector3>();
            foreach ((Vector3 foot, Vector3 normal, Cell cell) in shell.Walls)
            {
                Vector3 spot = foot + normal * .3f;
                if (cell.Equals(new Cell(14, 7)) || taken.Any(t => Vector3.Distance(t, TombGrid.ToWorld(cell)) < .1f)) continue;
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
                "You want out? The sun seal kept that door shut, and thieves broke it in five. Bring me the pieces and lay them on the table.",
                "Flame, light, heart, river and barrels. Each room hides one piece, and each room wants you to think. Lost? Call the light.");

            Transform snack = TombProps.Group("Snack break", g, At(5, 4, 0f, 1.25f));
            _props.Model("Crate", snack, new Vector3(-.85f, 0f, 0f), 160f);
            _props.Model("Crate", snack, new Vector3(.85f, 0f, 0f), 200f);
            _skeletons.Create(snack, "Bob", new Vector3(-.85f, 0f, 0f), 160f, Pose.Sit, false, "Sigh. I didn't die for this twice.");
            _skeletons.Create(snack, "Steve", new Vector3(.85f, 0f, 0f), 200f, Pose.Sit, false, "At least we have snacks. These potion pots? Cursed, but weirdly delicious.");

            _skeletons.Create(g, "Gater", At(2, 2, -1.7f, -1.5f), 20f, Pose.Kneel, true,
                "We dedicate our lives to you, the Azura Flame.", "At dawn it crawls out of the sand. At noon it stands on the horizon.");
            _skeletons.Create(g, "Billy", At(2, 2, 1.7f, -1.5f), 340f, Pose.Kneel, true,
                "We dedicate our lives to you, the Azura Flame.", "At dusk it sinks into the river. At night it only watches.");
            _skeletons.Create(g, "Luis", At(11, 3, 1.3f, -1.2f), 300f, Pose.Stand, false,
                "Another has come... drawn by greed, no doubt.", "Five mirrors, one sunbeam. Only their golden faces throw the light back.");
            _skeletons.Create(g, "Peter", At(8, 3, 0f, -1.3f), 0f, Pose.Stand, false, "They never learn. All they think is that the path is theirs to claim.");
            _skeletons.Create(g, "Freya", At(2, 14, -.1f, -1.2f), 285f, Pose.Kneel, false, "Why did my friend die? Why? Because of me?");

            _skeletons.Create(g, "the guardian", At(4, 11, 1.4f), 270f, Pose.Stand, false,
                "Centuries pass, yet none have dared breach the final gate.", "The barrel you seek? It stands in no corner.");
            _skeletons.Create(g, "the guardian", At(8, 14, 0f, -1.3f), 0f, Pose.Stand, false,
                "Our vigil is unending. Bound by oath, by blood... by bone.", "The barrel is not the water, and it does not touch the water.");
            _skeletons.Create(g, "the guardian", At(6, 14, 0f, -1.3f), 0f, Pose.Stand, false,
                "This vessel still stirs. The seal weakens. The old magic trembles.", "The sign on the barrel is not the sun.");
            _skeletons.Create(g, "the guardian", At(1, 12, -1.4f), 90f, Pose.Stand, false,
                "Then we remain, until the last breath of the world. For none shall claim what lies beyond.", "The sign on the barrel shows nothing that ever lived on its own.");

            _props.Model("Crate", g, At(2, 16, -.9f, .7f), 135f);
            _skeletons.Create(g, "Boz", At(2, 16, -.9f, .7f), 135f, Pose.Sit, false,
                "Nine barrels stand before you, but only one holds the key.", "Four guardians in the maze saw where it went. Ask each of them twice.");
            return teller;
        }

        private static SealTable PlaceTable(TombMaterials materials)
        {
            Transform item = TombProps.Group("Seal table", _root, At(11, 7), 270f);
            Transform look = _props.Model("SealTable", item, Vector3.zero, 0f, 1f, false);
            look.gameObject.AddComponent<MeshCollider>().sharedMesh = TombProps.LoadMesh("SealTable");
            Transform bed = TombProps.Group("Bed", _root, At(11, 7, 0f, 0f, .818f));
            Light glow = TombProps.PointLight(item, new Vector3(0f, 2.2f, 0f), new Color(1f, .82f, .48f), 0f, 12f);
            Renderer halo = _props.Glow("glow-gold", item, new Vector3(0f, 1.2f, 0f), 0f);
            var table = item.gameObject.AddComponent<SealTable>();
            var wedges = new SealWedge[TombProgress.PieceCount];
            for (int i = 0; i < wedges.Length; i++)
            {
                Transform wedge = TombProps.Group($"Wedge {i}", bed, Vector3.zero);
                Mesh mesh = TombProps.WedgeMesh(i, 1.415f, .10f);
                wedge.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                wedge.gameObject.AddComponent<MeshRenderer>().sharedMaterial = materials["seal"];
                var touch = wedge.gameObject.AddComponent<MeshCollider>();
                touch.sharedMesh = mesh;
                wedges[i] = wedge.gameObject.AddComponent<SealWedge>();
                AssetKit.Set(wedges[i], ("table", table), ("piece", i));
            }

            AssetKit.Set(table, ("wedges", wedges), ("halo", halo), ("glow", glow));
            return table;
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

        private static void PlaceStatues()
        {
            Transform group = TombProps.Group("Statues", _root, Vector3.zero);
            Transform great = _props.Model("Anubis", group, At(19, 2, .55f), 270f, 2.6f);
            AssetKit.Set(great.gameObject.AddComponent<Inscription>(), ("text",
                "Anubis, protector of the dead, weighs the heart of every soul. Only when both sides hang level is the way open."));
            TombProps.PointLight(great, new Vector3(0f, .5f, 1.5f), new Color(1f, .62f, .30f), 26f, 11f);
            foreach ((int x, int row, float yaw) in new[] { (15, 5, 135f), (19, 5, 225f), (15, 9, 45f), (19, 9, 315f) })
                _props.Model("Anubis", group, At(x, row, x == 15 ? -.7f : .7f, row == 5 ? .5f : -.5f), yaw, 2.1f);
            foreach (Vector3 place in new[]
            {
                At(11, 7, -3.4f, 6.3f), At(11, 7, -3.4f, -6.3f),
                At(19, 2, .5f, 3.1f), At(19, 2, .5f, -3.1f), At(15, 1, -1f, .8f), At(15, 3, -1f, -.8f)
            })
            {
                Transform bowl = _props.Model("Brazier", group, place, 0f, 2.5f);
                _props.Fire(bowl, new Vector3(0f, .29f, 0f), .50f, false, 14f);
            }

        }

        /// <summary>Everything that makes the two great halls feel larger than the people who built them.</summary>
        private static GreatHall PlaceGrandeur()
        {
            Transform hall = TombProps.Group("Great hall", _root, At(11, 7));
            var eyes = new List<Renderer>();
            void Column(Transform parent, Vector3 place)
            {
                Transform column = _props.Model("GreatColumn", parent, place, 0f, 1f, false);
                var touch = column.gameObject.AddComponent<CapsuleCollider>();
                (touch.radius, touch.height, touch.center) = (1.32f, 13.8f, new Vector3(0f, 6.9f, 0f));
            }

            void GreatBowl(Transform parent, Vector3 place)
            {
                Transform bowl = _props.Model("Brazier", parent, place, 0f, 5f);
                _props.Fire(bowl, new Vector3(0f, .29f, 0f), .42f, false, 15f, true, 20f);
                TombProps.Sound(bowl, Clip("fire"), .5f, 14f);
            }

            foreach (int side in new[] { -1, 1 })
            {
                Column(hall, new Vector3(-8f, 0f, side * 8.2f));
                Column(hall, new Vector3(3.5f, 0f, side * 8.2f));
                Transform king = _props.Model("Colossus", hall, new Vector3(7.5f, 0f, side * 4.78f), 270f);
                foreach (int eye in new[] { -1, 1 }) eyes.Add(_props.Glow("king-eye", king, new Vector3(eye * .195f, 7.845f, .24f), .62f));
                TombProps.PointLight(king, new Vector3(0f, 3.4f, 5.4f), new Color(1f, .70f, .42f), 15f, 14f);
                Light face = TombProps.PointLight(king, new Vector3(side * -1.2f, 5.2f, 6.4f), new Color(1f, .88f, .70f), 190f, 13f);
                face.type = LightType.Spot;
                face.transform.localRotation = Quaternion.LookRotation(new Vector3(side * 1.2f, 3f, -6.4f));
                (face.spotAngle, face.innerSpotAngle) = (44f, 20f);
                GreatBowl(hall, new Vector3(3.2f, 0f, side * 3.5f));
                _props.Block("Architrave", hall, new Vector3(0f, 13.3f, side * 8.2f), new Vector3(20f, 1f, 1.7f));
                _props.Block("Gate post", hall, new Vector3(9.6f, 2.75f, side * 2.3f), new Vector3(.8f, 5.5f, .56f));
            }

            foreach (float x in new[] { -8f, -3.2f, 3.2f }) _props.Block("Beam", hall, new Vector3(x, 13.25f, 0f), new Vector3(1.1f, 1.1f, 20f));
            _props.Block("Gate lintel", hall, new Vector3(9.55f, 5.0f, 0f), new Vector3(.9f, .7f, 5.3f));
            _props.Block("Gate cornice", hall, new Vector3(9.45f, 5.47f, 0f), new Vector3(1.1f, .24f, 5.8f));
            _props.Model("WingedSun", hall, new Vector3(9.75f, 6.75f, 0f), 270f, 1f, false);
            TombProps.PointLight(hall, new Vector3(6.4f, 7.6f, 0f), new Color(1f, .82f, .56f), 12f, 9f);

            // The sun through the roof falls on the table.
            _props.Sky(hall, new Vector3(0f, 18.7f, 0f), 4f);
            Renderer shaft = _props.Shaft(hall, new Vector3(0f, 18.4f, 0f), 18.3f, 1.55f, 2.7f);
            Light sun = TombProps.PointLight(hall, new Vector3(0f, 18f, 0f), new Color(1f, .95f, .86f), 190f, 26f);
            sun.type = LightType.Spot;
            sun.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            (sun.spotAngle, sun.innerSpotAngle, sun.shadows) = (17.5f, 12f, LightShadows.Soft);
            // What the bright floor throws back into the hall.
            Light bounce = TombProps.PointLight(hall, new Vector3(0f, 3.4f, 0f), new Color(1f, .93f, .82f), 7f, 17f);
            _props.Dust("Sun dust", hall, new Vector3(0f, 6f, 0f), new Vector3(3.6f, 11f, 3.6f), 60f, .035f, .8f, 11f, true);

            // An avenue of columns leads to the portal.
            Transform avenue = TombProps.Group("Avenue", _root, At(17, 7));
            foreach (int side in new[] { -1, 1 })
            {
                foreach (float x in new[] { -6.6f, -1.8f, 3f }) Column(avenue, new Vector3(x, 0f, side * 4.9f));
                _props.Block("Architrave", avenue, new Vector3(0f, 13.3f, side * 4.9f), new Vector3(20f, 1f, 1.7f));
                GreatBowl(avenue, new Vector3(6.4f, 0f, side * 5.6f));
                TombProps.PointLight(avenue, new Vector3(-3f, 1.2f, side * 7.6f), new Color(1f, .64f, .34f), 12f, 12f);
            }

            for (int step = 0; step < 3; step++)
                _props.Block("Step", avenue, new Vector3(7.7f + step * .35f, .1f + step * .2f, 0f), new Vector3(4.6f - step * .7f, .2f, 8.6f - step * .9f));

            var show = hall.gameObject.AddComponent<GreatHall>();
            AssetKit.Set(show, ("shaft", shaft), ("sun", sun), ("bounce", bounce), ("eyes", eyes));
            return show;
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

            // The rose in its golden vase and the golden web, from the first version.
            foreach ((string model, Vector3 place, float yaw) in new[] { ("Vase", At(1, 14, -.9f, -.9f), 45f), ("Web", At(8, 1, 0f, 1.2f), 180f), ("Osiris", At(9, 7, -1.0f, 5.2f), 90f), ("Mirror", At(9, 7, -1.0f, -3.4f), 90f) })
            {
                Transform plinth = _props.Model("Pedestal", group, place, yaw);
                plinth.localScale = new Vector3(.9f, .72f, .9f);
                _props.Model(model, group, place + Vector3.up * .735f, yaw, 1f, false);
                TombProps.PointLight(plinth, new Vector3(0f, 2f, .85f), new Color(1f, .80f, .50f), 1.5f, 3.2f);
            }

            Coffin(At(1, 7, -.2f, 1.25f), 90f);
            Coffin(At(12, 5, 3.7f, 1.0f), 90f);
            Coffin(At(12, 9, 3.7f, -1.0f), 90f);
            foreach ((int x, int row, float dx, float dz, string model, float scale) in new[]
            {
                (1, 7, -1.4f, -1.35f, "Jar", 1f), (1, 7, -.7f, -1.45f, "Jar", .7f), (2, 7, 1.2f, -1.4f, "Crate", .9f),
                (6, 4, 1.3f, -1.3f, "Jar", 1.05f), (6, 4, .6f, -1.4f, "Jar", .75f), (2, 4, -1.4f, 1.3f, "Crate", 1f), (2, 4, -1.4f, .4f, "Jar", .8f),
                (9, 8, -1.3f, -1.6f, "Jar", 1.2f), (9, 8, -1.4f, -.8f, "Jar", .8f),
                (2, 10, -1.4f, 1.35f, "Crate", 1f), (6, 10, .3f, 1.4f, "Jar", 1f), (6, 10, 1f, 1.45f, "Jar", .7f), (3, 14, .5f, 1.4f, "Jar", .9f),
                (5, 12, 0f, 1.4f, "Crate", .95f), (6, 18, 1.3f, -1.3f, "Crate", 1f), (6, 18, 1.3f, -.4f, "Crate", .85f), (2, 18, -1.3f, -1.3f, "Jar", 1.1f),
                (12, 2, 1.2f, 1.4f, "Jar", .9f), (13, 11, 1.3f, 1.3f, "Jar", 1f)
            }) _props.Model(model, group, At(x, row, dx, dz), (dx * 73f + dz * 41f) % 40f, scale);
        }

        private static Portal PlacePortal(TombMaterials materials)
        {
            Transform frame = TombProps.Group("Portal frame", _root, At(19, 7, .7f, 0f, .6f), 270f);
            Transform ring = _props.Ring(frame, new Vector3(0f, 3.1f, 0f), 2.95f, .26f);
            FitTrigger(ring);
            Transform heart = TombProps.Group("Portal", frame, new Vector3(0f, 3.1f, 0f));
            Transform disc = TombProps.Group("Disc", heart, Vector3.zero, 180f);
            disc.localScale = Vector3.one * 5.9f;
            disc.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var look = disc.gameObject.AddComponent<MeshRenderer>();
            look.sharedMaterial = materials["portal"];
            look.shadowCastingMode = ShadowCastingMode.Off;
            _props.Glow("glow-azure", heart, new Vector3(0f, 0f, .2f), 12f);
            TombProps.PointLight(heart, new Vector3(0f, 0f, 1.9f), new Color(.35f, .75f, 1f), 60f, 24f);
            TombProps.Sound(heart, Clip("portal"), .7f, 16f);
            var trigger = heart.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, -1.2f, 0f);
            trigger.size = new Vector3(4.2f, 3.8f, .8f);
            return heart.gameObject.AddComponent<Portal>();
        }

        private static void FitTrigger(Transform ring)
        {
            // Two posts keep the explorer from walking through the ring itself.
            for (int side = -1; side <= 1; side += 2)
            {
                var post = ring.gameObject.AddComponent<BoxCollider>();
                post.center = new Vector3(side * 2.95f, 0f, 0f);
                post.size = new Vector3(.5f, 6.2f, .5f);
            }
        }

        private static void PlaceProbes()
        {
            Transform group = TombProps.Group("Reflections", _root, Vector3.zero);
            foreach ((Vector3 place, Vector3 size) in new[]
            {
                (At(11, 7, -3f, 0f, 6.9f), new Vector3(26f, 13.8f, 20f)), (At(17, 7, 0f, 0f, 6.9f), new Vector3(20f, 13.8f, 20f)),
                (At(17, 2, -2.5f, 0f, 4.6f), new Vector3(25f, 9.2f, 12f)), (At(9, 2, 0f, 0f, 2f), new Vector3(20f, 4.2f, 12f)),
                (At(2, 2, 0f, 0f, 2.4f), new Vector3(12f, 4.2f, 12f)), (At(11, 12, 2f, -2f, 2f), new Vector3(16f, 4.2f, 16f)),
                (At(4, 17, 1.5f, 0f, 2f), new Vector3(20f, 4.2f, 12f)), (At(6, 12, 0f, 0f, 1.8f), new Vector3(20f, 3.5f, 4f)),
                (At(2, 14, 0f, 0f, 1.8f), new Vector3(16f, 3.5f, 4f)), (At(4, 7, 0f, 0f, 1.8f), new Vector3(30f, 3.5f, 4f))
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
            RenderSettings.fogDensity = .017f;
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

        private static void CreateGame(TextAsset plan, PuzzleRoom[] rooms, SealTable table, Guard storyteller, StoneDoor sealedDoor, Portal portal, GreatHall greatHall)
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
            _props.Dust("Air dust", head, new Vector3(0f, 0f, 3f), new Vector3(9f, 4f, 9f), 34f, .022f, .5f, 9f, true);

            var explorer = player.gameObject.AddComponent<Explorer>();
            AssetKit.Set(explorer, ("head", head), ("lantern", lantern));
            var interactor = player.gameObject.AddComponent<Interactor>();
            AssetKit.Set(interactor, ("head", head));

            var root = new GameObject("Game");
            var lights = root.AddComponent<TorchLights>();
            Light[] others = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Except(_props.Flames).ToArray();
            AssetKit.Set(lights, ("lights", _props.Flames), ("others", others), ("viewer", head));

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
            var music = root.AddComponent<AudioSource>();
            (music.clip, music.loop, music.volume) = (Clip("hall"), true, 0f);
            var sounds = root.AddComponent<TombSounds>();
            AssetKit.Set(sounds, ("music", music));
            AssetKit.Set(sounds, ("source", effects), ("steps", Enumerable.Range(1, 5).Select(i => Clip($"step{i}")).ToArray()));
            foreach (string name in new[] { "take", "place", "wrong", "wood", "reveal", "arrive", "awaken" }) AssetKit.Set(sounds, (name, Clip(name)));

            Transform guide = TombProps.Group("Guiding light", null, At(2, 7, 0f, 0f, 1.5f));
            _props.Glow("guide", guide, Vector3.zero, .55f);
            _props.Glow("glow-gold", guide, Vector3.zero, 1.8f);
            TombProps.PointLight(guide, Vector3.zero, new Color(1f, .86f, .56f), 3.4f, 8f);

            Transform titleView = TombProps.Group("Title view", null, At(8, 7, 3.0f, -1.7f, 1.35f), 80f);
            titleView.localRotation = Quaternion.Euler(-12f, 80f, 0f);
            Transform Mark(string name, Vector3 place) => TombProps.Group(name, _root, place);
            var game = root.AddComponent<TombGame>();
            AssetKit.Set(game, ("plan", plan), ("explorer", explorer), ("interactor", interactor), ("hud", hud), ("sounds", sounds),
                ("guide", guide.gameObject.AddComponent<GuideLight>()), ("rooms", rooms), ("table", table), ("sealedDoor", sealedDoor), ("portal", portal),
                ("storyteller", storyteller), ("hall", Mark("Hall", At(10, 7))), ("titleView", titleView), ("greatHall", greatHall));
            AssetKit.Set(greatHall, ("torches", lights), ("head", head));
            foreach (PathRoom path in rooms.OfType<PathRoom>()) AssetKit.Set(path, ("walker", player));
            root.AddComponent<DevAutoplay>();
        }

        private static void ConfigureProject()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            renderer.renderingMode = RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(renderer);
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 34f;
            pipeline.supportsHDR = true;
            // Browsers light object by object; this is the most they allow.
            pipeline.maxAdditionalLightsCount = 8;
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
