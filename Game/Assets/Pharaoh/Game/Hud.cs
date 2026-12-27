using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Pharaoh.Game
{
    /// <summary>Everything drawn on the screen: title, objective, prompts, subtitles, pause and the ending.</summary>
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        private VisualElement _root, _title, _play, _pause, _end, _captionBox, _objectiveBox, _promptBox, _dot, _fade, _pips;
        private Label _objective, _note, _prompt, _speaker, _caption, _result;
        private Button _start;
        private float _captionLeft, _fadeTarget = 0f, _fadeNow = 1f, _fadeSpeed = .7f;

        public event Action Started, Resumed, Restarted, Quit;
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
            _start = Find<Button>("start");
            _start.clicked += () => Started?.Invoke();
            Find<Button>("resume").clicked += () => Resumed?.Invoke();
            Find<Button>("restart").clicked += () => Restarted?.Invoke();
            Find<Button>("again").clicked += () => Restarted?.Invoke();
            foreach (string name in new[] { "quit", "quit-pause", "quit-end" }) Find<Button>(name).clicked += () => Quit?.Invoke();
            Find<Slider>("sensitivity").RegisterValueChangedCallback(e => SensitivityChanged?.Invoke(e.newValue));
            Find<Slider>("volume").RegisterValueChangedCallback(e => VolumeChanged?.Invoke(e.newValue));
            ShowTitle();
        }

        public void SetSliders(float sensitivity, float volume)
        {
            _root.Q<Slider>("sensitivity").SetValueWithoutNotify(sensitivity);
            _root.Q<Slider>("volume").SetValueWithoutNotify(volume);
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
