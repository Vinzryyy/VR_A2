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
            if (at < 0) yield break;
            _folder = arguments[at + 1];
            _game = GetComponent<TombGame>();
            _explorer = FindAnyObjectByType<Explorer>();
            _interactor = FindAnyObjectByType<Interactor>();

            yield return new WaitForSeconds(3f);
            yield return Shot("title");
            _game.Play();
            yield return new WaitUntil(() => _game.IsPlaying);
            yield return new WaitForSeconds(3f);
            yield return Shot("start");
            float began = Time.realtimeSinceStartup, frames = Time.frameCount;
            Time.timeScale = 4f;

            Guard[] guards = FindObjectsByType<Guard>();
            Guard teller = guards.First(g => g.Title == "the bone man");
            yield return Walk(TombGrid.ToWorld(new Cell(4, 7)));
            yield return Shot("crossroad");
            foreach (string name in new[] { "the right guard", "Bob", "Gater", "Freya" }) yield return Portrait(guards.First(g => g.Title == name));
            yield return Walk(teller.transform.position + teller.transform.forward * 1.9f);
            yield return Face(teller.transform.position + Vector3.up);
            yield return Shot("storyteller");
            while (_game.Progress.Step < Step.FindTreasures)
            {
                yield return new WaitForSeconds(5.2f);
                yield return Use(teller, 1.1f);
            }

            bool triedWrong = false;
            foreach (Treasure treasure in FindObjectsByType<Treasure>().OrderBy(t => t.Kind))
            {
                Vector3 front = treasure.transform.position + treasure.transform.forward * 1.5f;
                yield return Walk(front);
                yield return Face(treasure.transform.position + Vector3.up * .3f);
                yield return Shot(treasure.Kind.ToString());
                yield return Use(treasure, .3f);
                Pedestal[] pedestals = FindObjectsByType<Pedestal>();
                if (!triedWrong)
                {
                    triedWrong = true;
                    yield return Offer(pedestals.First(p => p.Answer != treasure.Kind));
                    Debug.Log($"SHOT wrong tries {_game.Progress.WrongTries}");
                }

                yield return Offer(pedestals.First(p => p.Answer == treasure.Kind));
                Debug.Log($"SHOT placed {_game.Progress.Placed}");
            }

            yield return Shot("hall-open");
            yield return new WaitForSeconds(5f);
            yield return Walk(TombGrid.ToWorld(new Cell(15, 7)));
            var inscription = FindAnyObjectByType<Inscription>();
            yield return Face(inscription.transform.position + Vector3.up * 1.6f);
            yield return Shot("anubis");
            yield return Walk(inscription.transform.position + inscription.transform.forward * 2.2f);
            yield return Use(inscription, .8f);
            yield return Shot("inscription");

            foreach (Sign sign in new[] { Sign.Eye, TombProgress.BarrelAnswer })
            {
                Barrel barrel = FindObjectsByType<Barrel>().First(b => b.Sign == sign);
                Vector3 place = barrel.transform.position;
                yield return Walk(TombGrid.ToWorld(new Cell(17, 11)) + Vector3.forward);
                if (sign == Sign.Eye) yield return Face(TombGrid.ToWorld(new Cell(17, 13)) + Vector3.up * .5f);
                if (sign == Sign.Eye) yield return Shot("barrels");
                Vector3 aisle = place + new Vector3(1.55f, 0f, 1.2f);
                yield return Follow(new[] { new Vector3(aisle.x, 0f, TombGrid.ToWorld(new Cell(17, 11)).z + 1f), aisle, place + Vector3.forward * 1.2f });
                yield return Use(barrel, .5f);
                if (sign == TombProgress.BarrelAnswer) yield return Shot("scarab");
                yield return Follow(new[] { aisle, new Vector3(aisle.x, 0f, TombGrid.ToWorld(new Cell(17, 11)).z + 1f) });
            }

            foreach (Sign sign in new[] { Sign.Cobra, TombProgress.PlateAnswer })
            {
                PressurePlate plate = FindObjectsByType<PressurePlate>().First(p => p.Sign == sign);
                yield return Walk(plate.transform.position + Vector3.back * 1.3f);
                yield return Use(plate, 0f);
                yield return Shot("plate");
                yield return new WaitForSeconds(1.5f);
            }

            yield return new WaitForSeconds(5f);
            yield return Walk(TombGrid.ToWorld(new Cell(17, 3)));
            var portal = FindAnyObjectByType<Portal>();
            yield return Face(portal.transform.position + Vector3.up * .2f);
            yield return Shot("portal");
            float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - began);
            yield return Walk(portal.transform.position);
            yield return new WaitForSeconds(4f);
            yield return Shot("end");
            Debug.Log($"SHOT finished {_game.Progress.Step} wrong {_game.Progress.WrongTries} fps {fps:0}");
            Application.Quit();
        }

        private IEnumerator Portrait(Guard guard)
        {
            yield return Walk(guard.transform.position + guard.transform.forward * 1.7f);
            yield return Face(guard.transform.position + Vector3.up * .95f);
            yield return Shot(guard.Title);
        }

        private IEnumerator Offer(Pedestal pedestal)
        {
            Vector3 place = pedestal.transform.position;
            yield return Walk(place + pedestal.transform.forward * 1.5f);
            yield return Use(pedestal, .7f);
            yield return Shot($"offer-{pedestal.Answer}");
            yield return new WaitForSeconds(1f);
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
                    if (to.magnitude < .3f) break;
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
            string path = Path.Combine(_folder, $"u{_shots++:00}-{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"SHOT {name}");
            yield return null;
            yield return null;
        }
#endif
    }
}
