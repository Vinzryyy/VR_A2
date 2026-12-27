using UnityEngine;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Pharaoh.Core;
#endif

namespace Pharaoh.Game
{
    /// <summary>
    /// Test tool: plays the whole game through the real controls' code path and saves pictures.
    /// Runs only in development builds started with <c>-shots folder</c>.
    /// </summary>
    public sealed class DevAutoplay : MonoBehaviour
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private TombGame _game;
        private Explorer _explorer;
        private Interactor _interactor;
        private string _folder;
        private int _shots;

        private IEnumerator Start()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(arguments, "-shots");
            while (Platform.IsBrowser && Application.absoluteURL.Contains("look"))
            {
                Debug.Log($"SHOT yaw {FindAnyObjectByType<Explorer>().transform.eulerAngles.y:0.0}");
                yield return new WaitForSecondsRealtime(.5f);
            }

            bool inBrowser = Platform.IsBrowser && Application.absoluteURL.Contains("auto");
            if (at < 0 && !inBrowser) yield break;
            _folder = inBrowser ? null : arguments[at + 1];
            _game = GetComponent<TombGame>();
            _explorer = FindAnyObjectByType<Explorer>();
            _interactor = FindAnyObjectByType<Interactor>();

            foreach (PuzzleRoom room in FindObjectsByType<PuzzleRoom>())
                room.Moved += (_, outcome) =>
                {
                    if (outcome == Outcome.Wrong) Debug.Log($"SHOT wrong {room.Kind} at {_explorer.transform.position}, time {Time.time:0.00}");
                };
            yield return new WaitForSeconds(3f);
            yield return Shot("title");
            string wish = inBrowser ? Application.absoluteURL : string.Join(" ", arguments);
            foreach (Level level in Enum.GetValues(typeof(Level)))
                if (wish.Contains($"level={level}")) _game.Choose(level);
            _game.Play();
            yield return new WaitUntil(() => _game.IsPlaying);
            yield return new WaitForSeconds(3f);
            yield return Shot("start");
            float began = Time.realtimeSinceStartup, frames = Time.frameCount;
            Time.timeScale = 6f;

            yield return Walk(TombGrid.ToWorld(new Cell(8, 7)) + Vector3.right * 3.4f);
            Time.timeScale = 1f;
            yield return Face(new Vector3(54f, 5.4f, -28f));
            yield return new WaitForSeconds(1.2f);
            yield return Shot("hall");
            yield return Face(new Vector3(50f, 7.6f, -23f));
            yield return Shot("colossus");
            yield return Walk(TombGrid.ToWorld(new Cell(10, 7)) + Vector3.forward * 2f);
            yield return Face(new Vector3(51f, 7.4f, -23.2f));
            yield return Shot("king");
            Time.timeScale = 6f;

            Guard[] guards = FindObjectsByType<Guard>();
            Guard teller = guards.First(g => g.Title == "the bone man");
            yield return Walk(teller.transform.position + teller.transform.forward * 1.9f);
            yield return Face(teller.transform.position + Vector3.up);
            yield return Shot("storyteller");
            while (_game.Progress.Step < Step.FindPieces)
            {
                yield return new WaitForSeconds(5.2f);
                yield return Use(teller, 1.1f);
            }

            yield return Flames();
            yield return Beam();
            yield return Scale();
            yield return River();
            yield return Barrels();
            yield return Seal();
            float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - began);

            yield return Follow(new[] { TombGrid.ToWorld(new Cell(9, 7)) });
            yield return Face(new Vector3(54f, 5.4f, -28f));
            yield return new WaitForSeconds(5f);
            yield return Shot("awakening");
            yield return Face(new Vector3(51f, 7.4f, -23.2f));
            yield return Shot("eyes");
            yield return new WaitForSeconds(9f);
            yield return Follow(new[] { new Vector3(41f, 0f, -30.6f), new Vector3(46.6f, 0f, -29f) });
            yield return Walk(TombGrid.ToWorld(new Cell(15, 7)));
            var portal = FindAnyObjectByType<Portal>();
            yield return Face(portal.transform.position + Vector3.up * 1.2f);
            yield return Shot("portal");
            yield return Walk(portal.transform.position);
            yield return new WaitForSeconds(6f);
            yield return Shot("end");
            Debug.Log($"SHOT finished {_game.Progress.Step} mistakes {_game.Mistakes} fps {fps:0}");
            Application.Quit();
        }

        private static T Room<T>() where T : PuzzleRoom => FindAnyObjectByType<T>();

        private IEnumerator Take(PuzzleRoom room)
        {
            yield return new WaitForSeconds(2f);
            Piece piece = room.Piece;
            yield return Face(piece.transform.position + Vector3.up * 1.25f);
            yield return Shot($"piece-{room.Kind}");
            yield return Use(piece, 1.25f);
            Debug.Log($"SHOT taken {_game.Progress.Taken} {room.Kind}, mistakes so far {_game.Mistakes}");
        }

        private static Vector3 Front(Component item, float distance) => item.transform.position + item.transform.forward * distance;

        private IEnumerator Flames()
        {
            var room = Room<FlameRoom>();
            yield return Walk(room.Entrance);
            yield return Face(room.transform.position + Vector3.up);
            yield return Shot("flames");
            FlameBowl[] bowls = room.GetComponentsInChildren<FlameBowl>();
            // One mistake on purpose: the first right, the second wrong.
            foreach (Sign sign in new[] { FlamePuzzle.Order[0], FlamePuzzle.Order[3] }.Concat(FlamePuzzle.Order))
            {
                FlameBowl bowl = bowls.First(b => b.Sign == sign);
                if (bowl.Prompt == null) continue;
                yield return Follow(new[] { room.Entrance, Front(bowl, 1.5f) });
                yield return Use(bowl, .8f);
            }

            yield return Follow(new[] { room.Entrance, Front(room.Piece, 1.5f) });
            yield return Take(room);
        }

        private IEnumerator Beam()
        {
            var room = Room<BeamRoom>();
            yield return Walk(TombGrid.ToWorld(new Cell(10, 3)));
            yield return Face(TombGrid.ToWorld(new Cell(8, 1)) + Vector3.up);
            yield return Shot("beam");
            for (int i = 1; i <= 3; i++)
            {
                _game.Hint();
                yield return new WaitForSeconds(1f);
                yield return Shot($"hint-{i}");
            }

            var stands = new (Cell mirror, Vector3 place, int turns)[]
            {
                (new Cell(9, 1), new Vector3(36f, 0f, -6.2f), 3), (new Cell(9, 3), new Vector3(36f, 0f, -9.9f), 6), (new Cell(7, 3), new Vector3(30f, 0f, -11.3f), 5),
                (new Cell(7, 2), new Vector3(30.1f, 0f, -8f), 2), (new Cell(10, 2), new Vector3(38.2f, 0f, -9.3f), 4)
            };
            yield return Follow(new[] { new Vector3(38f, 0f, -10.4f) });
            foreach ((Cell cell, Vector3 place, int turns) in stands)
            {
                TurnMirror mirror = room.GetComponentsInChildren<TurnMirror>().First(m => m.Cell.Equals(cell));
                yield return Follow(new[] { new Vector3(33f, 0f, -8.6f), place });
                for (int i = 0; i < turns; i++) yield return Use(mirror, 1.2f);
            }

            yield return Follow(new[] { new Vector3(38f, 0f, -10.4f), TombGrid.ToWorld(new Cell(10, 3)) });
            yield return Face(TombGrid.ToWorld(new Cell(8, 1)) + Vector3.up);
            yield return Shot("beam-solved");
            yield return Follow(new[] { TombGrid.ToWorld(new Cell(11, 3)), Front(room.Piece, 1.5f) });
            yield return Take(room);
        }

        private IEnumerator Scale()
        {
            var room = Room<ScaleRoom>();
            yield return Walk(TombGrid.ToWorld(new Cell(15, 2)));
            yield return Face(room.transform.position + Vector3.up * 1.2f);
            yield return Shot("scale");
            ScaleWeight[] weights = room.GetComponentsInChildren<ScaleWeight>().OrderBy(w => w.Index).ToArray();
            Vector3[] places = weights.Select(w => w.transform.position + Vector3.forward * 1.5f).ToArray();
            foreach (int index in new[] { 0, 1 })
            {
                yield return Follow(new[] { places[index] });
                yield return Use(weights[index], .1f);
            }

            yield return new WaitForSeconds(2f);
            // The first weight is now on the scale, so it has to be taken back from there.
            yield return Follow(new[] { room.transform.position + new Vector3(-1.8f, 0f, -1.9f) });
            yield return Use(weights[0], .1f);
            yield return Follow(new[] { places[3] });
            yield return Use(weights[3], .1f);
            yield return new WaitForSeconds(4f);
            yield return Follow(new[] { TombGrid.ToWorld(new Cell(15, 2)) });
            yield return Face(room.transform.position + Vector3.up * 1.2f);
            yield return Shot("scale-solved");
            yield return Follow(new[] { TombGrid.ToWorld(new Cell(15, 1)) + Vector3.back, Front(room.Piece, 1.5f) });
            yield return Take(room);
        }

        private IEnumerator River()
        {
            var room = Room<PathRoom>();
            yield return Walk(room.Entrance);
            yield return Face(room.TilePosition(2, 3));
            yield return Shot("path");
            yield return Follow(new[] { new Vector3(room.TilePosition(0, 2).x, 0f, room.Entrance.z), room.TilePosition(0, 2) });
            yield return new WaitForSeconds(2f);
            Vector3 last = room.Entrance;
            for (int row = 0; row < PathRoom.Rows; row++)
            {
                Vector3 tile = room.TilePosition(row, Array.IndexOf(PathPuzzle.Tiles[row], PathPuzzle.Order[row]));
                yield return Follow(new[] { new Vector3(tile.x, 0f, last.z), tile });
                last = tile;
                if (row != 1) continue;
                yield return Face(room.TilePosition(3, 2));
                yield return Shot("path-half");
            }

            yield return Follow(new[] { Front(room.Piece, 1.5f) });
            yield return Take(room);
        }

        private IEnumerator Barrels()
        {
            var room = Room<BarrelRoom>();
            foreach (Guard guard in FindObjectsByType<Guard>().Where(g => g.Title == "the guardian"))
            {
                yield return Walk(Front(guard, 1.6f));
                yield return new WaitForSeconds(5f);
                yield return Use(guard, 1.1f);
            }

            yield return Shot("guardian");
            _game.ToggleNotes();
            yield return new WaitForSeconds(2.5f);
            yield return Shot("notes");
            _game.ToggleNotes();
            yield return Walk(room.Entrance);
            yield return Face(room.transform.position + Vector3.up * .5f);
            yield return Shot("barrels");
            foreach (Sign sign in new[] { Sign.Horizon, BarrelPuzzle.Answer })
            {
                Barrel barrel = room.GetComponentsInChildren<Barrel>().First(b => b.Sign == sign);
                Vector3 place = barrel.transform.position, aisle = place + new Vector3(1.55f, 0f, 1.2f), top = new(aisle.x, 0f, room.Entrance.z);
                yield return Follow(new[] { top, aisle, place + Vector3.forward * 1.2f });
                yield return Use(barrel, .5f);
                yield return Follow(new[] { aisle, top });
            }

            yield return Follow(new[] { Front(room.Piece, 1.5f) });
            yield return Take(room);
        }

        private IEnumerator Seal()
        {
            var table = FindAnyObjectByType<SealTable>();
            Vector3 middle = table.transform.position;
            yield return Walk(TombGrid.ToWorld(new Cell(10, 7)));
            yield return Follow(new[] { middle + Vector3.left * 2.2f });
            yield return Use(table, .85f);
            yield return new WaitForSeconds(1.5f);
            yield return Face(middle + Vector3.up * .8f);
            yield return Shot("seal-broken");
            _game.Hint();
            yield return new WaitForSeconds(1f);
            yield return Shot("seal-hint");
            for (int slot = 1; slot < TombProgress.PieceCount && !table.Puzzle.IsWhole; slot++)
            {
                int wanted = (table.Puzzle[slot - 1] + 1) % TombProgress.PieceCount;
                if (table.Puzzle[slot] == wanted) continue;
                foreach (int target in new[] { slot, table.SlotOf(wanted) })
                {
                    SealWedge wedge = table.WedgeAt(target);
                    Vector3 out_ = Quaternion.Euler(0f, target * 72f, 0f) * Vector3.forward;
                    float from = Mathf.Atan2(_explorer.transform.position.x - middle.x, _explorer.transform.position.z - middle.z) * Mathf.Rad2Deg;
                    float turn = Mathf.DeltaAngle(from, target * 72f);
                    yield return Follow(Enumerable.Range(1, 6).Select(i => middle + Quaternion.Euler(0f, from + turn * i / 6f, 0f) * Vector3.forward * 2.35f));
                    yield return Face(middle + out_ * .95f + Vector3.up * .92f);
                    yield return null;
                    if (_interactor.Target != wedge) Debug.LogWarning($"SHOT PROBLEM: looking at {_interactor.Target} instead of {wedge}");
                    _interactor.UseTarget();
                }

                yield return new WaitForSeconds(1f);
            }

            yield return Face(middle + Vector3.up * .8f);
            yield return Shot("seal-whole");
        }

        private IEnumerator Use(Interactable item, float height)
        {
            yield return Face(item.transform.position + Vector3.up * height);
            yield return null;
            yield return null;
            if (_interactor.Target != item) Debug.LogWarning($"SHOT PROBLEM: looking at {_interactor.Target} instead of {item}");
            _interactor.UseTarget();
            yield return null;
        }

        private IEnumerator Face(Vector3 point)
        {
            _explorer.Autopilot = Vector3.zero;
            yield return new WaitForSeconds(.4f);
            _explorer.LookAt(point);
            yield return new WaitForSeconds(.6f);
        }

        private IEnumerator Walk(Vector3 target)
        {
            var way = _game.Map.Path(TombGrid.ToCell(_explorer.transform.position), TombGrid.ToCell(target)).Select(TombGrid.ToWorld).ToList();
            if (way.Count > 0) way[^1] = target;
            if (way.Count > 1) way.RemoveAt(0);
            yield return Follow(way);
        }

        private IEnumerator Follow(System.Collections.Generic.IEnumerable<Vector3> way)
        {
            foreach (Vector3 point in way)
            {
                float limit = Time.time + 9f;
                while (true)
                {
                    Vector3 to = Vector3.ProjectOnPlane(point - _explorer.transform.position, Vector3.up);
                    if (to.magnitude < .3f || _explorer.Frozen) break;
                    if (Time.time > limit)
                    {
                        Debug.LogWarning($"SHOT PROBLEM: stuck at {_explorer.transform.position} on the way to {point}");
                        break;
                    }

                    // Slide around furniture when something is in the way.
                    Vector3 direction = to.normalized;
                    Vector3 chest = _explorer.transform.position + Vector3.up * .6f;
                    if (to.magnitude > .9f && Physics.SphereCast(chest, .3f, direction, out RaycastHit hit, .8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        direction = Vector3.ProjectOnPlane(Vector3.Cross(Vector3.up, hit.normal) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, hit.normal), direction) + .01f), Vector3.up).normalized;
                    _explorer.LookAt(_explorer.Head.position + Vector3.Slerp(_explorer.transform.forward, direction, Time.deltaTime * 8f));
                    _explorer.Autopilot = direction;
                    yield return null;
                }
            }

            _explorer.Autopilot = Vector3.zero;
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            if (_folder == null)
            {
                // The page takes the picture when it reads this line.
                Debug.Log($"SHOT {name}");
                yield return new WaitForSecondsRealtime(1.5f);
                yield break;
            }

            string path = Path.Combine(_folder, $"u{_shots++:00}-{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"SHOT {name}");
            yield return null;
            yield return null;
        }
#endif
    }
}
