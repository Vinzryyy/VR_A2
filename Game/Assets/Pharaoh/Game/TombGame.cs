using System.Collections;
using System.Linq;
using Pharaoh.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Pharaoh.Game
{
    /// <summary>Connects what the explorer does to the rules, and the rules to doors, light, sound and text.</summary>
    public sealed class TombGame : MonoBehaviour
    {
        [SerializeField] private TextAsset plan;
        [SerializeField] private Explorer explorer;
        [SerializeField] private Interactor interactor;
        [SerializeField] private Hands hands;
        [SerializeField] private Hud hud;
        [SerializeField] private TombSounds sounds;
        [SerializeField] private GuideLight guide;
        [SerializeField] private StoneDoor hallDoor;
        [SerializeField] private StoneDoor gate;
        [SerializeField] private Portal portal;
        [SerializeField] private Guard storyteller;
        [SerializeField] private Transform hall;
        [SerializeField] private Transform barrelRoom;
        [SerializeField] private Transform plateRoom;
        [SerializeField] private Transform titleView;

        private const string SensitivityKey = "sensitivity", VolumeKey = "volume";
        private const float HallRadius = 5.6f;

        private readonly TombProgress _progress = new();
        private Treasure[] _treasures;
        private PressurePlate[] _plates;
        private InputAction _use, _hint, _menu;
        private Transform _head;
        private float _started;
        private bool _playing;
        private int _hints;

        public TombProgress Progress => _progress;
        public TombMap Map { get; private set; }
        public bool IsPlaying => _playing;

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
            Time.timeScale = 1f;
        }

        private void OnEnable()
        {
            _use.Enable();
            _hint.Enable();
            _menu.Enable();
        }

        private void OnDisable()
        {
            _use.Disable();
            _hint.Disable();
            _menu.Disable();
        }

        private void Start()
        {
            _treasures = FindObjectsByType<Treasure>();
            _plates = FindObjectsByType<PressurePlate>();
            foreach (Interactable item in FindObjectsByType<Interactable>()) item.Used += Use;
            foreach (Guard guard in FindObjectsByType<Guard>()) guard.Spoke += OnSpoke;
            explorer.Stepped += sounds.Step;
            portal.Entered += _progress.EnterPortal;
            _progress.StepChanged += OnStep;
            _progress.HallOpened += () => StartCoroutine(OpenDoor(hallDoor));
            _progress.GateOpened += () => StartCoroutine(OpenDoor(gate));

            hud.Started += Play;
            hud.Resumed += Resume;
            hud.Restarted += () => SceneManager.LoadScene(0);
            hud.Quit += Application.Quit;
            hud.SensitivityChanged += SetSensitivity;
            hud.VolumeChanged += SetVolume;
            SetSensitivity(PlayerPrefs.GetFloat(SensitivityKey, 1f));
            SetVolume(PlayerPrefs.GetFloat(VolumeKey, .8f));
            hud.SetSliders(explorer.Sensitivity, AudioListener.volume);
            guide.Stop();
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

        public void Play()
        {
            if (_playing) return;
            StartCoroutine(Enter());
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
            hud.ShowPrompt(interactor.Prompt);
            if (_use.WasPressedThisFrame()) interactor.UseTarget();
            if (_hint.WasPressedThisFrame()) Hint();
            Vector3 away = explorer.transform.position - hall.position;
            if (_progress.Step == Step.FollowLight && Mathf.Max(Mathf.Abs(away.x), Mathf.Abs(away.z)) < HallRadius) _progress.ReachHall();
        }

        private void Use(Interactable item)
        {
            switch (item)
            {
                case Treasure treasure:
                    hands.Take(treasure);
                    sounds.Take();
                    break;
                case Pedestal pedestal when hands.Held != null:
                    Offer(pedestal);
                    break;
                case Pedestal pedestal:
                    hud.Say(null, pedestal.Riddle);
                    break;
                case Guard guard:
                    guard.SayNext();
                    break;
                case Inscription inscription:
                    hud.Say(null, inscription.Text);
                    break;
                case Barrel barrel:
                    Search(barrel);
                    break;
                case PressurePlate plate:
                    Press(plate);
                    break;
            }
        }

        private void Offer(Pedestal pedestal)
        {
            string title = hands.Held.Title;
            if (_progress.Place(hands.Held.Kind, pedestal.Answer))
            {
                hands.PlaceOn(pedestal.Top);
                pedestal.Fill();
                sounds.Place();
                guide.Stop();
                ShowObjective();
                return;
            }

            sounds.Wrong();
            hud.Say(null, $"The stone stays cold. The {title} does not answer this riddle.\n{pedestal.Riddle}");
        }

        private void Search(Barrel barrel)
        {
            barrel.Tip();
            sounds.Wood();
            if (_progress.OpenBarrel(barrel.Sign))
            {
                sounds.Reveal();
                hud.Say(null, "Under the feather, a golden scarab. It is warm.");
                return;
            }

            hud.Say(null, "Nothing but dust and an old smell.");
        }

        private void Press(PressurePlate plate)
        {
            bool right = _progress.PressPlate(plate.Sign);
            plate.Press(right);
            if (right) sounds.Place();
            else
            {
                sounds.Wrong();
                hud.Say(null, "The plate throws the scarab back into your hand.");
            }
        }

        private void OnSpoke(Guard guard, string line)
        {
            hud.Say(guard.Title, line);
            if (guard == storyteller && guard.HasSaidEverything) _progress.HearGuard();
        }

        private void OnStep(Step step)
        {
            guide.Stop();
            foreach (PressurePlate plate in _plates) plate.WantsScarab = step == Step.UsePlate;
            ShowObjective();
            switch (step)
            {
                case Step.FollowLight: guide.Lead(Map, explorer.transform, hall.position); break;
                case Step.FindScarab: guide.Lead(Map, explorer.transform, barrelRoom.position); break;
                case Step.UsePlate: guide.Lead(Map, explorer.transform, plateRoom.position); break;
                case Step.EnterPortal: portal.gameObject.SetActive(true); break;
                case Step.Escaped: StartCoroutine(Leave()); break;
            }
        }

        private void ShowObjective()
        {
            int total = _progress.Step == Step.FindTreasures ? TombProgress.TreasureCount : 0;
            (string text, string note) = _progress.Step switch
            {
                Step.FollowLight => ("Follow the shining light", "WASD to walk, Shift to run"),
                Step.HearGuard => ("Listen to the skeleton by the entrance of the hall", "E to talk"),
                Step.FindTreasures => ("Find the five treasures and answer the riddles", "H for a guiding light"),
                Step.FindScarab => ("Nine barrels, one golden scarab", "The great Anubis may know which"),
                Step.UsePlate => ("Only one plate opens the last gate", "Read Anubis again"),
                Step.EnterPortal => ("Go into the portal", "Through the gate in the north"),
                _ => ("", "")
            };
            hud.ShowObjective(text, note, _progress.Placed, total);
        }

        /// <summary>Sends the guiding light to the next useful place.</summary>
        public void Hint()
        {
            _hints++;
            Vector3 target = _progress.Step switch
            {
                Step.FollowLight or Step.HearGuard => storyteller.transform.position,
                Step.FindTreasures => hands.Held != null ? hall.position : NearestTreasure(),
                Step.FindScarab => barrelRoom.position,
                Step.UsePlate => plateRoom.position,
                _ => portal.transform.position
            };
            guide.Lead(Map, explorer.transform, target);
        }

        private Vector3 NearestTreasure()
        {
            Cell here = TombGrid.ToCell(explorer.transform.position);
            return _treasures.Where(t => !t.IsPlaced).Select(t => t.transform.position)
                .OrderBy(p => Map.Path(here, TombGrid.ToCell(p)).Count).First();
        }

        private IEnumerator OpenDoor(StoneDoor door)
        {
            yield return new WaitForSeconds(1.2f);
            door.Open();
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
            hud.ShowEnd($"You escaped in {(int)seconds / 60} min {(int)seconds % 60:00} s, with {_hints} {(_hints == 1 ? "hint" : "hints")} and {_progress.WrongTries} wrong {(_progress.WrongTries == 1 ? "try" : "tries")}.");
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
