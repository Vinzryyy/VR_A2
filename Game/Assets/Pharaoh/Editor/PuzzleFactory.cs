using System;
using System.Linq;
using Pharaoh.Core;
using Pharaoh.Game;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pharaoh.EditorTools
{
    /// <summary>Builds the five puzzle rooms, each with the pedestal its piece rises from.</summary>
    public sealed class PuzzleFactory
    {
        private readonly TombProps _props;
        private readonly TombMaterials _materials;
        private readonly Transform _root;
        private readonly TextAsset _plan;

        public PuzzleFactory(TombProps props, TombMaterials materials, Transform root, TextAsset plan) =>
            (_props, _materials, _root, _plan) = (props, materials, root, plan);

        public PuzzleRoom[] Create() => new PuzzleRoom[] { Flames(), Beam(), Scale(), Path(), Barrels() };

        private static Vector3 At(float x, float row, float dx = 0f, float dz = 0f, float y = 0f) =>
            new(x * TombGrid.Size + dx, y, -row * TombGrid.Size + dz);

        private T Room<T>(string name, Vector3 place, Vector3 entrance, Vector3 pedestal, float yaw, string[] hints, params Vector3[] fill) where T : PuzzleRoom
        {
            Transform room = TombProps.Group(name, _root, place);
            var puzzle = room.gameObject.AddComponent<T>();
            // A soft light without shadows, so signs and paintings stay readable away from the torches.
            foreach (Vector3 spot in fill) TombProps.PointLight(room, spot - place + Vector3.up * 2.9f, new Color(1f, .82f, .62f), 11f, 14f);
            Transform door = TombProps.Group("Entrance", room, entrance - place);
            AssetKit.Set(puzzle, ("piece", CreatePiece(room, puzzle.Kind, pedestal - place, yaw)), ("hints", hints), ("entrance", door));
            return puzzle;
        }

        private Piece CreatePiece(Transform room, PuzzleKind kind, Vector3 place, float yaw)
        {
            Transform stand = TombProps.Group($"Piece {kind}", room, place, yaw);
            _props.Model("Pedestal", stand, Vector3.zero).localScale = new Vector3(1f, .82f, 1f);
            Transform look = TombProps.Group("Look", stand, new Vector3(0f, 1.32f, 0f));
            Transform wedge = TombProps.Group("Wedge", look, new Vector3(0f, -.22f, .02f));
            wedge.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            wedge.localScale = Vector3.one * .34f;
            wedge.gameObject.AddComponent<MeshFilter>().sharedMesh = TombProps.WedgeMesh((int)kind, 1.415f, .10f);
            wedge.gameObject.AddComponent<MeshRenderer>().sharedMaterial = _materials["seal"];
            _props.Glow("glow-gold", look, Vector3.zero, 1.5f);
            TombProps.PointLight(look, new Vector3(0f, .3f, .3f), new Color(1f, .80f, .46f), 1.5f, 5f);
            var touch = stand.gameObject.AddComponent<BoxCollider>();
            (touch.center, touch.size) = (new Vector3(0f, 1.32f, 0f), new Vector3(.6f, .75f, .6f));
            var piece = stand.gameObject.AddComponent<Piece>();
            AssetKit.Set(piece, ("kind", kind), ("look", look), ("touch", touch));
            return piece;
        }

        private FlameRoom Flames()
        {
            var room = Room<FlameRoom>("Flame room", At(2, 2), At(2, 3), At(2, 1, 0f, .3f), 180f,
                new[] { "The kneeling guards know the order. Talk to both of them, twice.", "They pray about one day, from dawn to night. Each sign is one moment of it." }, At(2, 2));
            (Sign sign, float x, float z)[] places = { (Sign.Eye, -4.4f, 3.6f), (Sign.Water, 4.4f, 3.6f), (Sign.Scarab, 4.4f, -2.8f), (Sign.Horizon, -4.4f, -2.8f) };
            FlameBowl[] bowls = Array.ConvertAll(places, p =>
            {
                var place = new Vector3(p.x, 0f, p.z);
                Transform item = TombProps.Group($"Bowl {p.sign}", room.transform, place, Quaternion.LookRotation(new Vector3(0f, 0f, -.6f) - place).eulerAngles.y);
                _props.Model("Pedestal", item, Vector3.zero).localScale = new Vector3(1.25f, .72f, 1.25f);
                _props.SignPlate(p.sign, item, new Vector3(0f, .36f, .325f), Quaternion.Euler(-4f, 0f, 0f), .42f);
                Transform bowl = _props.Model("Brazier", item, Vector3.up * .74f, 0f, 1.25f);
                Transform fire = TombProps.Group("Azure fire", bowl, Vector3.zero);
                _props.Fire(fire, new Vector3(0f, .28f, 0f), .62f, true, 7f, false);
                fire.gameObject.SetActive(false);
                var interactable = item.gameObject.AddComponent<FlameBowl>();
                AssetKit.Set(interactable, ("sign", p.sign), ("fire", fire.gameObject));
                return interactable;
            });
            AssetKit.Set(room, ("bowls", bowls));
            return room;
        }

        private BeamRoom Beam()
        {
            var room = Room<BeamRoom>("Beam room", At(9, 2), At(11, 3), At(11, 1, .6f, .6f), 200f,
                new[] { "The light has to end in the crystal by the north wall. Look where it stops now.", "Follow the light from the lens. The first mirror that stops it or sends it to a bare wall is the one to turn." }, At(8, 2), At(10, 2));
            Vector3 middle = room.transform.position;
            TurnMirror[] mirrors = Array.ConvertAll(TombPuzzles.Mirrors, m =>
            {
                Transform item = TombProps.Group($"Mirror {m.cell}", room.transform, TombGrid.ToWorld(m.cell) - middle);
                _props.Model("Pedestal", item, Vector3.zero).localScale = new Vector3(.9f, .54f, .9f);
                Transform head = _props.Model("Mirror", item, Vector3.up * .55f, m.facing * 45f, 1.68f);
                var mirror = item.gameObject.AddComponent<TurnMirror>();
                AssetKit.Set(mirror, ("head", head));
                return mirror;
            });

            Vector3 height = Vector3.up * BeamRoom.Height;
            Transform source = TombProps.Group("Sun lens", room.transform, TombGrid.ToWorld(TombPuzzles.BeamSource) - middle);
            _props.Model("Pedestal", source, Vector3.zero).localScale = new Vector3(.9f, 1.02f, .9f);
            Transform ring = _props.Ring(source, height, 1.62f, .16f);
            ring.localRotation = Quaternion.Euler(0f, 90f, 0f);
            ring.localScale = Vector3.one * .19f;
            _props.Glow("guide", source, height, .8f);
            TombProps.PointLight(source, height + Vector3.right * .4f, new Color(1f, .86f, .56f), 3f, 7f);

            Transform crystal = TombProps.Group("Crystal", room.transform, TombGrid.ToWorld(TombPuzzles.BeamCrystal) - middle);
            _props.Model("Pedestal", crystal, Vector3.zero).localScale = new Vector3(.9f, .98f, .9f);
            _props.Model("Crystal", crystal, Vector3.up * 1.02f, 0f, 1.45f, false);
            Transform shine = TombProps.Group("Shine", crystal, height);
            _props.Glow("glow-azure", shine, Vector3.zero, 3.4f);
            TombProps.PointLight(shine, new Vector3(0f, .2f, -.4f), new Color(.45f, .85f, 1f), 9f, 11f);
            shine.gameObject.SetActive(false);

            var line = TombProps.Group("Beam", room.transform, Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = _materials["beam"];
            line.widthMultiplier = .24f;
            line.numCornerVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.textureMode = LineTextureMode.Stretch;
            Transform end = TombProps.Group("Beam end", room.transform, height);
            _props.Glow("guide", end, Vector3.zero, .4f);
            TombProps.PointLight(end, Vector3.zero, new Color(1f, .86f, .56f), 1.6f, 4f);
            AssetKit.Set(room, ("plan", _plan), ("mirrors", mirrors), ("beam", line), ("end", end), ("crystalGlow", shine.gameObject));
            return room;
        }

        private ScaleRoom Scale()
        {
            var room = Room<ScaleRoom>("Scale room", At(17, 2), At(15, 2), At(17, 1, 0f, .7f), 180f,
                new[] { "Both sides must hang level. Try the stones one at a time and watch how far the arm moves.", "Two stones are enough, and the heaviest is one of them." }, At(16, 2), At(18, 3));
            Transform t = room.transform;
            t.rotation = Quaternion.identity;
            Transform scale = TombProps.Group("Scale", t, Vector3.zero, 270f);
            _props.Model("ScaleStand", scale, Vector3.zero);
            Transform arm = _props.Model("ScaleArm", scale, new Vector3(0f, 1.62f, 0f), 0f, 1f, false);
            var pans = new Transform[2];
            for (int i = 0; i < 2; i++) pans[i] = _props.Model("ScalePan", arm, new Vector3(i == 0 ? .94f : -.94f, -.03f, .075f), 0f, 1f, false);
            _props.Model("Heart", pans[0], new Vector3(0f, -.765f, 0f), 0f, 1.1f, false);
            TombProps.PointLight(scale, new Vector3(0f, 2.8f, 1.3f), new Color(1f, .82f, .55f), 6f, 7f);

            var weights = new ScaleWeight[TombPuzzles.Weights.Length];
            Vector2[] spots = { new(-.09f, .07f), new(.10f, .02f), new(-.02f, -.13f), new(.05f, .16f) };
            for (int i = 0; i < weights.Length; i++)
            {
                float size = .62f * Mathf.Pow(TombPuzzles.Weights[i], .36f);
                var place = new Vector3((i - 1.5f) * 3f, 0f, -4.9f);
                _props.Model("Pedestal", t, place).localScale = new Vector3(1f, .9f, 1f);
                Transform shelf = TombProps.Group($"Shelf {i}", t, place + Vector3.up * .915f);
                Transform spot = TombProps.Group($"Spot {i}", pans[1], new Vector3(spots[i].x, -.765f, spots[i].y));
                Transform item = TombProps.Group($"Weight {i}", t, place + Vector3.up * .915f, 20f * i);
                _props.Model("Weight", item, Vector3.zero, 0f, size);
                weights[i] = item.gameObject.AddComponent<ScaleWeight>();
                AssetKit.Set(weights[i], ("index", i), ("shelf", shelf), ("pan", spot));
            }

            AssetKit.Set(room, ("arm", arm), ("pans", pans), ("weights", weights));
            return room;
        }

        private PathRoom Path()
        {
            var size = new Vector2(16f / PathRoom.Columns, 2f);
            Vector3 corner = At(9.5f, 11.5f);
            var room = Room<PathRoom>("River room", corner, At(11, 11, 0f, .3f), At(11, 14, 2f, -.7f), 0f,
                new[] { "Read what the jackal by the entrance says. It tells a story in four parts, and there are four rows.", "River, feather, sun, life. One sign for each row. A row you have crossed is safe everywhere." }, At(10.5f, 12.3f), At(12.5f, 12.3f), At(11.5f, 13.8f));
            var tiles = new Transform[PathRoom.Rows * PathRoom.Columns];
            for (int i = 0; i < tiles.Length; i++)
            {
                int row = i / PathRoom.Columns, column = i % PathRoom.Columns;
                Transform tile = TombProps.Group($"Tile {row} {column}", room.transform, new Vector3((column + .5f) * size.x, 0f, -(row + .5f) * size.y));
                GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                slab.name = "Slab";
                slab.transform.SetParent(tile, false);
                slab.transform.localScale = new Vector3(size.x - .14f, .08f, size.y - .14f);
                slab.GetComponent<Renderer>().sharedMaterial = _materials["basalt"];
                // Read from the entrance in the north, so up on the sign points south.
                _props.SignPlate(PathPuzzle.Tiles[row][column], tile, new Vector3(0f, .043f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.back), 1.25f);
                tiles[i] = tile;
            }

            Transform start = TombProps.Group("Start", room.transform, At(11, 11, 0f, .6f, .1f) - corner);
            Transform jackal = _props.Model("Anubis", room.transform, At(10, 11, -1.1f, 1f) - corner, 105f, .8f);
            AssetKit.Set(jackal.gameObject.AddComponent<Inscription>(), ("text",
                "\"First the dead cross the river. Then their heart is weighed against a feather. Then the sun rises for them once more, and they are given life.\""));
            TombProps.PointLight(jackal, new Vector3(0f, 1.8f, 1.6f), new Color(1f, .74f, .42f), 3f, 6f);
            AssetKit.Set(room, ("start", start), ("tiles", tiles), ("tileSize", size), ("dim", _materials["sign"]), ("lit", _materials["sign-lit"]));
            return room;
        }

        private BarrelRoom Barrels()
        {
            var room = Room<BarrelRoom>("Barrel room", At(4, 17, 0f, -.6f), At(4, 16, 0f, .8f), At(6, 16, .6f, .5f), 225f,
                new[] { "Four guardians stand in the maze. Each knows one thing about the barrel, if you ask twice.", "No corner, not beside the water, not the sun, and nothing that ever lived." }, At(3, 16.6f), At(5, 16.6f));
            var barrels = new Barrel[BarrelPuzzle.Grid.Length];
            for (int i = 0; i < barrels.Length; i++)
            {
                Sign sign = BarrelPuzzle.Grid[i / 3, i % 3];
                // Seen from the entrance, so the first column is on the explorer's left.
                Transform barrel = _props.Model("Barrel", room.transform, new Vector3((1 - i % 3) * 3.1f, 0f, (1 - i / 3) * 2.4f));
                _props.SignPlate(sign, barrel, new Vector3(0f, .46f, .368f), Quaternion.identity, .36f);
                ParticleSystem dust = _props.Dust("Barrel dust", barrel, new Vector3(0f, .5f, .4f), new Vector3(.7f, .4f, .7f), 40f, .6f, .12f, 1.6f, false);
                barrels[i] = barrel.gameObject.AddComponent<Barrel>();
                AssetKit.Set(barrels[i], ("sign", sign), ("dust", dust));
            }

            AssetKit.Set(room, ("barrels", barrels));
            return room;
        }
    }
}
