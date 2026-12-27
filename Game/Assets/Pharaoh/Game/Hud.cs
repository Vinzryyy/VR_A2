using System;
using System.Collections.Generic;
using System.Linq;
using Pharaoh.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pharaoh.Game
{
    /// <summary>Everything drawn on the screen: title, objective, prompts, subtitles, pause and the ending.</summary>
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        private VisualElement _root, _title, _play, _pause, _end, _captionBox, _objectiveBox, _promptBox, _dot, _fade, _pips, _notesBox, _notesList, _noted;
        private Label _objective, _note, _prompt, _speaker, _caption, _result, _place;
        private Button _start;
        private float _captionLeft, _fadeTarget = 0f, _fadeNow = 1f, _fadeSpeed = .7f;

        public event Action Started, Resumed, Restarted, Quit;
        public event Action<Level> LevelChosen;
        public event Action<float> SensitivityChanged, VolumeChanged;

        private void OnEnable()
        {
            _root = document.rootVisualElement;
            T Find<T>(string name) where T : VisualElement => _root.Q<T>(name) ?? throw new InvalidOperationException($"No {name} in the layout");
            (_title, _play, _pause, _end) = (Find<VisualElement>("title"), Find<VisualElement>("play"), Find<VisualElement>("pause"), Find<VisualElement>("end"));
            (_captionBox, _objectiveBox, _promptBox) = (Find<VisualElement>("caption-box"), Find<VisualElement>("objective-box"), Find<VisualElement>("prompt-box"));
            (_dot, _fade, _pips) = (Find<VisualElement>("dot"), Find<VisualElement>("fade"), Find<VisualElement>("pips"));
            (_objective, _note, _prompt) = (Find<Label>("objective"), Find<Label>("note"), Find<Label>("prompt"));
            (_speaker, _caption, _result) = (Find<Label>("speaker"), Find<Label>("caption"), Find<Label>("result"));
            _place = Find<Label>("place");
            (_notesBox, _notesList, _noted) = (Find<VisualElement>("notes"), Find<VisualElement>("notes-list"), Find<VisualElement>("noted"));
            _start = Find<Button>("start");
            _start.clicked += () => Started?.Invoke();
            foreach (Level level in Enum.GetValues(typeof(Level))) Find<Button>($"level-{level}").clicked += () => LevelChosen?.Invoke(level);
            Find<Button>("resume").clicked += () => Resumed?.Invoke();
            Find<Button>("restart").clicked += () => Restarted?.Invoke();
            Find<Button>("again").clicked += () => Restarted?.Invoke();
            foreach (string name in new[] { "quit", "quit-pause", "quit-end" }) Find<Button>(name).clicked += () => Quit?.Invoke();
            // A browser tab is closed by the browser.
            if (Platform.IsBrowser)
                foreach (string name in new[] { "quit", "quit-pause", "quit-end" }) Find<Button>(name).style.display = DisplayStyle.None;
            Find<Slider>("sensitivity").RegisterValueChangedCallback(e => SensitivityChanged?.Invoke(e.newValue));
            Find<Slider>("volume").RegisterValueChangedCallback(e => VolumeChanged?.Invoke(e.newValue));
            ShowTitle();
        }

        public void SetSliders(float sensitivity, float volume)
        {
            _root.Q<Slider>("sensitivity").SetValueWithoutNotify(sensitivity);
            _root.Q<Slider>("volume").SetValueWithoutNotify(volume);
        }

        public void ShowLevel(Level chosen)
        {
            foreach (Level level in Enum.GetValues(typeof(Level))) _root.Q<Button>($"level-{level}").EnableInClassList("level-chosen", level == chosen);
            _root.Q<Label>("level-note").text = chosen switch
            {
                Level.Easy => "A light leads the way, hints come by themselves, mistakes cost little.",
                Level.Normal => "You find the way. Help comes when you ask for it.",
                _ => "Nobody offers help, and no hint tells the answer."
            };
        }

        public void ShowTitle()
        {
            Only(_title);
            _start.schedule.Execute(() => _start.Focus());
        }

        public void ShowPlay() => Only(_play);

        public void ShowPause()
        {
            Only(_pause);
            _root.Q<Button>("resume").Focus();
        }

        public void ShowEnd(string result)
        {
            _result.text = result;
            Only(_end);
            _root.Q<Button>("again").Focus();
        }

        public void ShowObjective(string text, string note, int done, int total)
        {
            if (_objective.text != text)
            {
                _objectiveBox.AddToClassList("objective-new");
                _objectiveBox.schedule.Execute(() => _objectiveBox.RemoveFromClassList("objective-new")).StartingIn(60);
            }

            _objective.text = text;
            _note.text = note;
            _pips.style.display = total > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            while (_pips.childCount < total)
            {
                var pip = new VisualElement();
                pip.AddToClassList("pip");
                _pips.Add(pip);
            }

            for (int i = 0; i < _pips.childCount; i++) _pips[i].EnableInClassList("pip-full", i < done);
        }

        public void ShowPrompt(string text)
        {
            bool visible = !string.IsNullOrEmpty(text);
            _promptBox.EnableInClassList("hidden", !visible);
            _dot.EnableInClassList("dot-active", visible);
            if (visible) _prompt.text = text;
        }

        public void Say(string speaker, string text)
        {
            _speaker.text = speaker;
            _speaker.style.display = speaker == null ? DisplayStyle.None : DisplayStyle.Flex;
            _caption.text = text;
            _captionBox.RemoveFromClassList("hidden");
            _captionLeft = Mathf.Clamp(text.Length * .065f, 3f, 14f);
        }

        public void ToggleNotes(IReadOnlyList<string> notes)
        {
            _notesBox.ToggleInClassList("notes-open");
            FillNotes(notes);
        }

        /// <summary>A short sign that a clue was written down.</summary>
        public void ShowNoted(IReadOnlyList<string> notes)
        {
            FillNotes(notes);
            _noted.RemoveFromClassList("hidden");
            _noted.schedule.Execute(() => _noted.AddToClassList("hidden")).StartingIn(3500);
        }

        private void FillNotes(IReadOnlyList<string> notes)
        {
            _notesList.Clear();
            foreach (string note in notes.DefaultIfEmpty("Nothing yet. Guards and inscriptions fill these pages."))
            {
                var line = new Label(note);
                line.AddToClassList("note-line");
                _notesList.Add(line);
            }
        }

        /// <summary>The name of a place, large across the screen, for a few seconds.</summary>
        public void ShowPlace(string text)
        {
            _place.text = text;
            _place.AddToClassList("place-open");
            _place.schedule.Execute(() => _place.RemoveFromClassList("place-open")).StartingIn(4200);
        }

        public void FadeTo(float value, float seconds) => (_fadeTarget, _fadeSpeed) = (value, 1f / seconds);

        private void Update()
        {
            _captionLeft -= Time.deltaTime;
            if (_captionLeft <= 0f) _captionBox.AddToClassList("hidden");
            _fadeNow = Mathf.MoveTowards(_fadeNow, _fadeTarget, Mathf.Min(Time.unscaledDeltaTime, .05f) * _fadeSpeed);
            _fade.style.opacity = _fadeNow;
        }

        private void Only(VisualElement screen)
        {
            foreach (VisualElement one in new[] { _title, _play, _pause, _end }) one.style.display = one == screen ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
