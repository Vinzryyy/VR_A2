using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Pharaoh.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Pharaoh.Game
{
    /// <summary>Connects the puzzles and the explorer to the story, and the story to doors, light, sound and text.</summary>
    public sealed class TombGame : MonoBehaviour
    {
        [SerializeField] private TextAsset plan;
        [SerializeField] private Explorer explorer;
        [SerializeField] private Interactor interactor;
        [SerializeField] private Hud hud;
        [SerializeField] private TombSounds sounds;
        [SerializeField] private GuideLight guide;
        [SerializeField] private PuzzleRoom[] rooms;
        [SerializeField] private SealTable table;
        [SerializeField] private StoneDoor sealedDoor;
        [SerializeField] private Portal portal;
        [SerializeField] private Guard storyteller;
        [SerializeField] private Transform hall;
        [SerializeField] private Transform titleView;
        [SerializeField] private GreatHall greatHall;

        private const string SensitivityKey = "sensitivity", VolumeKey = "volume", LevelKey = "level";
        private const float HallRadius = 5.6f;

        private readonly TombProgress _progress = new();
        private readonly Notebook _notebook = new();
        private readonly StuckWatch _stuck = new();
        private InputAction _use, _hint, _menu, _notes;
        private Transform _head;
        private float _started;
        private bool _playing;
        private int _hints, _mistakes;
        private Level _level;
        private LevelRules _rules = LevelRules.For(Level.Easy);
        private char _room;
        private bool _hadMouse;

        private static readonly Dictionary<char, string> PlaceNames = new()
        {
            ['H'] = "Hall of the Sun", ['A'] = "Chamber of the Azure Flame", ['W'] = "Chamber of the Sunbeam", ['S'] = "Hall of Judgement",
            ['T'] = "River of the Dead", ['B'] = "The Royal Cellar", ['P'] = "Avenue of the Jackals"
        };

        private readonly HashSet<char> _seen = new();

        public TombProgress Progress => _progress;
        public TombMap Map { get; private set; }
        public bool IsPlaying => _playing;
        public int Mistakes => _mistakes;

        private void Awake()
        {
            Map = new TombMap(plan.text);
            _head = explorer.Head;
            _use = new InputAction(binding: "<Keyboard>/e");
            _use.AddBinding("<Mouse>/leftButton");
            _use.AddBinding("<Gamepad>/buttonSouth");
            _hint = new InputAction(binding: "<Keyboard>/h");
            _hint.AddBinding("<Gamepad>/buttonNorth");
            _menu = new InputAction(binding: "<Keyboard>/escape");
            _menu.AddBinding("<Gamepad>/start");
            _notes = new InputAction(binding: "<Keyboard>/tab");
            _notes.AddBinding("<Gamepad>/select");
            Time.timeScale = 1f;
        }

        private void OnEnable()
        {
            _use.Enable();
            _hint.Enable();
            _menu.Enable();
            _notes.Enable();
        }

        private void OnDisable()
        {
            _use.Disable();
            _hint.Disable();
            _menu.Disable();
            _notes.Disable();
        }

        private void Start()
        {
            foreach (PuzzleRoom room in rooms)
            {
                room.Moved += OnMoved;
                room.Said += text => hud.Say(null, text);
                room.Piece.Used += _ => Take(room.Piece);
                if (room is PathRoom path) path.ThrownBack += place => StartCoroutine(ThrowBack(place));
            }

            foreach (Guard guard in FindObjectsByType<Guard>())
            {
                guard.Used += _ => guard.SayNext();
                guard.Spoke += OnSpoke;
            }

            foreach (Inscription inscription in FindObjectsByType<Inscription>()) inscription.Used += _ => ReadInscription(inscription);
            table.Laid += OnLaid;
            table.Moved += OnSealMoved;
            explorer.Stepped += sounds.Step;
            portal.Entered += _progress.EnterPortal;
            _progress.StepChanged += OnStep;

            hud.Started += Play;
            hud.Resumed += Resume;
            hud.LevelChosen += Choose;
            Choose((Level)Mathf.Clamp(PlayerPrefs.GetInt(LevelKey, 0), 0, 2));
            hud.Restarted += () => SceneManager.LoadScene(0);
            hud.Quit += Application.Quit;
            hud.SensitivityChanged += SetSensitivity;
            hud.VolumeChanged += SetVolume;
            SetSensitivity(PlayerPrefs.GetFloat(SensitivityKey, 1f));
            SetVolume(PlayerPrefs.GetFloat(VolumeKey, .8f));
            hud.SetSliders(explorer.Sensitivity, AudioListener.volume);
            guide.Stop();
            sounds.Music = .55f;
            portal.gameObject.SetActive(false);
            StartCoroutine(TitleShot());
        }

        /// <summary>Behind the title the camera drifts slowly through the hall.</summary>
        private IEnumerator TitleShot()
        {
            Transform home = _head.parent;
            _head.SetParent(titleView, false);
            explorer.enabled = false;
            while (!_playing)
            {
                float t = Time.time * .16f;
                _head.SetLocalPositionAndRotation(new Vector3(Mathf.Sin(t) * 1.1f, Mathf.Sin(t * .7f) * .16f, 0f), Quaternion.Euler(0f, Mathf.Sin(t) * -4f, 0f));
                yield return null;
            }

            _head.SetParent(home, false);
        }

        public void Choose(Level level)
        {
            if (_playing) return;
            (_level, _rules) = (level, LevelRules.For(level));
            (_stuck.Patience, _stuck.MistakeLimit) = (_rules.Patience, _rules.MistakeLimit);
            foreach (PuzzleRoom room in rooms) room.Follow(_rules);
            PlayerPrefs.SetInt(LevelKey, (int)level);
            hud.ShowLevel(level);
        }

        public void Play()
        {
            if (!_playing) StartCoroutine(Enter());
        }

        private IEnumerator Enter()
        {
            hud.FadeTo(1f, .7f);
            yield return new WaitForSeconds(.8f);
            _playing = true;
            yield return null;
            explorer.enabled = true;
            explorer.Frozen = false;
            _started = Time.time;
            foreach (Guard guard in FindObjectsByType<Guard>()) guard.Watch(_head);
            LockMouse(true);
            hud.ShowPlay();
            hud.FadeTo(0f, 2f);
            OnStep(_progress.Step);
        }

        private void Update()
        {
            if (!_playing || _progress.Step == Step.Escaped) return;
            if (_menu.WasPressedThisFrame())
            {
                if (Time.timeScale > 0f) Pause();
                else Resume();
                return;
            }

            if (Time.timeScale <= 0f) return;
            if (Platform.IsBrowser && !HoldMouse()) return;
            hud.ShowPrompt(interactor.Prompt);
            if (_use.WasPressedThisFrame()) interactor.UseTarget();
            if (_hint.WasPressedThisFrame()) Hint();
            if (_notes.WasPressedThisFrame()) ToggleNotes();
            OfferHelp();
            NoticeRoom();
            Vector3 away = explorer.transform.position - hall.position;
            if (_progress.Step == Step.FollowLight && Mathf.Max(Mathf.Abs(away.x), Mathf.Abs(away.z)) < HallRadius) _progress.ReachHall();
        }

        /// <summary>Speaks up only when somebody is stuck in front of a puzzle, never while they get on well.</summary>
        private void OfferHelp()
        {
            PuzzleRoom room = CurrentRoom();
            // Help that comes by itself must not take a piece out of somebody's hand.
            bool atTable = table.CanArrange && table.Picked == null && Vector3.Distance(explorer.transform.position, table.transform.position) < 5f;
            if (!_rules.OffersHelp || !atTable && (room == null || room.Piece.IsVisible)) _stuck.Progress();
            else if (!_stuck.Tick(Time.deltaTime)) return;
            else if (_rules.HintsComeAlone) GiveHint();
            else hud.Say(null, "Stuck? Press H. The first hint is only a push, the third is the answer.");
        }

        public void ToggleNotes() => hud.ToggleNotes(_notebook.Notes);

        private PuzzleRoom CurrentRoom()
        {
            Vector3 here = explorer.transform.position;
            char letter = Map.Room(TombGrid.ToCell(here));
            return rooms.FirstOrDefault(r => !_progress.HasTaken(r.Kind) && Map.Room(TombGrid.ToCell(r.Entrance)) == letter);
        }

        private void ReadInscription(Inscription inscription)
        {
            hud.Say(null, inscription.Text);
            Note(inscription.Text);
        }

        private void Note(string text)
        {
            if (_notebook.Write(text)) hud.ShowNoted(_notebook.Notes);
        }

        /// <summary>The first step into a great room gets its name, and the music follows the explorer.</summary>
        private void NoticeRoom()
        {
            char room = Map.Room(TombGrid.ToCell(explorer.transform.position));
            if (room == _room) return;
            _room = room;
            if (_rules.LightLeads && _progress.Step == Step.FindPieces)
            {
                if (CurrentRoom() != null) guide.Stop();
                else if (!guide.IsGuiding) LeadToNext();
            }

            sounds.Music = room switch { 'H' or 'P' => .62f, 'S' => .42f, '.' => .10f, _ => .20f };
            if (!PlaceNames.TryGetValue(room, out string place) || !_seen.Add(room)) return;
            hud.ShowPlace(place);
            if (room is 'H' or 'P') sounds.Arrive();
        }

        private void OnMoved(PuzzleRoom room, Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.Right:
                    _stuck.Progress();
                    sounds.Take();
                    break;
                case Outcome.Wrong:
                    _mistakes++;
                    _stuck.Mistake();
                    sounds.Wrong();
                    break;
                case Outcome.Solved: sounds.Reveal(); break;
            }
        }

        private void Take(Piece piece)
        {
            piece.Take();
            sounds.Place();
            table.Carry(piece.Kind);
            guide.Stop();
            _progress.TakePiece(piece.Kind);
            ShowObjective();
            int left = TombProgress.PieceCount - _progress.Taken;
            if (_rules.LightLeads && _progress.Step == Step.FindPieces) LeadToNext();
            if (left > 0) hud.Say(null, $"A piece of the sun seal. {left} still missing.");
        }

        private void OnLaid()
        {
            _stuck.Progress();
            if (_progress.Step == Step.RestoreSeal) guide.Stop();
            sounds.Place();
            if (table.CanArrange) hud.Say(null, "All five are here, but in the wrong order. Pick up one piece, then the one it should trade places with.");
        }

        private void OnSealMoved(Outcome outcome)
        {
            _stuck.Progress();
            if (outcome != Outcome.Solved)
            {
                sounds.Take();
                return;
            }

            sounds.Awaken();
            greatHall.Awaken();
            _progress.RestoreSeal();
        }

        private IEnumerator ThrowBack(Vector3 place)
        {
            explorer.Frozen = true;
            hud.FadeTo(1f, .25f);
            yield return new WaitForSeconds(.4f);
            explorer.Teleport(place);
            hud.FadeTo(0f, .8f);
            // Whoever still holds the key would walk straight back in the dark.
            yield return new WaitForSeconds(.9f);
            explorer.Frozen = false;
        }

        private void OnSpoke(Guard guard, string line)
        {
            hud.Say(guard.Title, line);
            if (guard.IsClue(line)) Note($"{char.ToUpper(guard.Title[0])}{guard.Title[1..]}: {line}");
            if (guard == storyteller && guard.HasSaidEverything) _progress.HearGuard();
        }

        private void OnStep(Step step)
        {
            guide.Stop();
            ShowObjective();
            switch (step)
            {
                case Step.FollowLight:
                case Step.RestoreSeal:
                    guide.Lead(Map, explorer.transform, hall.position);
                    break;
                case Step.HearGuard when _rules.LightLeads:
                    guide.Lead(Map, explorer.transform, BesideStoryteller);
                    break;
                case Step.FindPieces when _rules.LightLeads:
                    LeadToNext();
                    break;
                case Step.EnterPortal:
                    portal.gameObject.SetActive(true);
                    StartCoroutine(OpenDoor());
                    break;
                case Step.Escaped:
                    StartCoroutine(Leave());
                    break;
            }
        }

        private void ShowObjective()
        {
            (string text, string note) = _progress.Step switch
            {
                Step.FollowLight => ("Follow the shining light", "WASD to walk, Shift to run, mouse or left and right arrow to look"),
                Step.HearGuard => ("Listen to the skeleton by the entrance of the hall", "Click or press E to talk"),
                Step.FindPieces => ("Find the five pieces of the sun seal", _rules.LightLeads ? "The light leads to the next puzzle. H for help, Tab for your notes" : "H for help, Tab for your notes"),
                Step.RestoreSeal => ("Put the sun seal back together", "On the round table in the hall"),
                Step.EnterPortal => ("Go into the portal", "The sealed door is open"),
                _ => ("", "")
            };
            hud.ShowObjective(text, note, _progress.Taken, _progress.Step is Step.FindPieces or Step.RestoreSeal ? TombProgress.PieceCount : 0);
        }

        /// <summary>Inside an unsolved puzzle this gives a hint in words, elsewhere a light shows the way.</summary>
        public void Hint()
        {
            _hints++;
            GiveHint();
        }

        /// <summary>The light must not blind anybody who looks at the storyteller.</summary>
        private Vector3 BesideStoryteller => storyteller.transform.position + storyteller.transform.right * 1.7f;

        private PuzzleRoom NextRoom()
        {
            Vector3 here = explorer.transform.position;
            return rooms.Where(r => !_progress.HasTaken(r.Kind)).OrderBy(r => Walk(here, r.Entrance)).FirstOrDefault();
        }

        private void LeadToNext()
        {
            PuzzleRoom next = NextRoom();
            if (next != null) guide.Lead(Map, explorer.transform, next.Entrance);
        }

        private void GiveHint()
        {
            _stuck.Progress();
            PuzzleRoom current = CurrentRoom();
            PuzzleRoom next = NextRoom();
            if (_progress.Step is Step.FollowLight or Step.HearGuard) guide.Lead(Map, explorer.transform, BesideStoryteller);
            else if (_progress.Step == Step.EnterPortal) guide.Lead(Map, explorer.transform, portal.transform.position);
            else if (table.CanArrange && _rules.GivesAnswer)
            {
                table.ShowNextSwap();
                hud.Say(null, "Two pieces are raised. Let them trade places.");
            }
            else if (table.CanArrange) hud.Say(null, "The picture must run on from each piece to its neighbour.");
            else if (next == null) guide.Lead(Map, explorer.transform, hall.position);
            else if (current != null && current.Piece.IsVisible) hud.Say(null, "The piece is waiting on its pedestal.");
            else if (current != null)
            {
                string hint = current.Hints.Next();
                hud.Say($"Hint {current.Hints.Given} of {current.Hints.Total}", hint);
            }
            else guide.Lead(Map, explorer.transform, next.Entrance);
        }

        private int Walk(Vector3 from, Vector3 to) => Map.Path(TombGrid.ToCell(from), TombGrid.ToCell(to)).Count;

        private IEnumerator OpenDoor()
        {
            yield return new WaitForSeconds(GreatHall.Seconds);
            sealedDoor.Open();
            if (_rules.LightLeads) guide.Lead(Map, explorer.transform, portal.transform.position);
        }

        private IEnumerator Leave()
        {
            float seconds = Time.time - _started;
            explorer.Frozen = true;
            sounds.Reveal();
            hud.ShowPrompt(null);
            hud.FadeTo(1f, 1.6f);
            yield return new WaitForSeconds(1.8f);
            LockMouse(false);
            hud.ShowEnd($"You escaped on {_level} in {(int)seconds / 60} min {(int)seconds % 60:00} s, with {_hints} {(_hints == 1 ? "hint" : "hints")} and {_mistakes} {(_mistakes == 1 ? "mistake" : "mistakes")}.");
        }

        /// <summary>In a browser Esc takes the mouse away without telling the game, so losing the mouse means pause.</summary>
        private bool HoldMouse()
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool lost = _hadMouse && !locked;
            _hadMouse = locked;
            if (lost)
            {
                Pause();
                return false;
            }

            // The browser may refuse the mouse right after Esc. The next click asks again.
            if (!locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) LockMouse(true);
            return true;
        }

        public void Pause()
        {
            Time.timeScale = 0f;
            AudioListener.pause = true;
            LockMouse(false);
            hud.ShowPause();
        }

        public void Resume()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            _hadMouse = false;
            LockMouse(true);
            hud.ShowPlay();
        }

        private void OnDestroy() => AudioListener.pause = false;

        private void SetSensitivity(float value)
        {
            explorer.Sensitivity = value;
            PlayerPrefs.SetFloat(SensitivityKey, value);
        }

        private static void SetVolume(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(VolumeKey, value);
        }

        private static void LockMouse(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
