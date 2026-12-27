using System;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A skeleton guard. It sways, watches the explorer and moves its jaw while it talks.</summary>
    public sealed class Guard : Interactable
    {
        [SerializeField] private string title;
        [SerializeField, TextArea] private string[] lines;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform skull;
        [SerializeField] private Transform jaw;
        [SerializeField] private Renderer[] eyes;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip[] rattles;
        [SerializeField] private float greetDistance = 4.2f;
        [SerializeField] private bool givesClues;

        private Quaternion _chestRest, _jawRest;
        private Transform _watched;
        private float _seed, _talk, _next, _open;
        private int _line;
        private bool _greeted;

        /// <summary>Raised for each new line: the guard and what it says.</summary>
        public event Action<Guard, string> Spoke;

        /// <summary>Everything after the greeting of such a guard is worth writing down.</summary>
        public bool IsClue(string line) => givesClues && line != lines[0];

        public string Title => title;
        public bool HasSaidEverything { get; private set; }

        private void Awake()
        {
            _chestRest = chest.localRotation;
            _jawRest = jaw.localRotation;
            _seed = transform.position.x * 3.1f + transform.position.z;
        }

        public override string Prompt => _talk > 0f ? null : _greeted && !HasSaidEverything ? $"{char.ToUpper(title[0])}{title[1..]} has more to say" : $"Talk to {title}";

        public void Watch(Transform target) => _watched = target;

        public void SayNext()
        {
            string line = lines[_line];
            _line = (_line + 1) % lines.Length;
            HasSaidEverything |= _line == 0;
            _greeted = true;
            _talk = Mathf.Clamp(line.Length * .045f, 1.2f, 5f);
            Spoke?.Invoke(this, line);
        }

        private void Update()
        {
            if (_watched == null) return;

            Vector3 to = _watched.position - skull.position;
            bool near = to.sqrMagnitude < greetDistance * greetDistance;
            if (near && !_greeted && !Physics.Linecast(skull.position + to.normalized * .3f, _watched.position)) SayNext();

            float time = Time.time + _seed;
            chest.localRotation = _chestRest * Quaternion.Euler(Mathf.Sin(time * .9f) * 1.3f, Mathf.Sin(time * .37f) * 2.5f, Mathf.Sin(time * .6f) * .8f);
            Turn(to, time);
            Talk();
        }

        private void Turn(Vector3 to, float time)
        {
            Quaternion rest = chest.rotation * Quaternion.Euler(Mathf.Sin(time * .5f) * 3f, Mathf.Sin(time * .23f) * 9f, 0f);
            Quaternion wish = rest;
            if (to.sqrMagnitude < 64f && Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(to, Vector3.up)) < 100f)
                wish = Quaternion.RotateTowards(rest, Quaternion.LookRotation(to), 72f);
            skull.rotation = Quaternion.Slerp(skull.rotation, wish, 1f - Mathf.Exp(-3.5f * Time.deltaTime));
        }

        private void Talk()
        {
            _talk -= Time.deltaTime;
            _next -= Time.deltaTime;
            if (_talk > 0f && _next <= 0f)
            {
                _next = UnityEngine.Random.Range(.09f, .19f);
                _open = UnityEngine.Random.Range(.35f, 1f);
                voice.pitch = UnityEngine.Random.Range(.85f, 1.15f);
                voice.PlayOneShot(rattles[UnityEngine.Random.Range(0, rattles.Length)], .5f);
            }

            _open = Mathf.MoveTowards(_open, 0f, Time.deltaTime * 6f);
            jaw.localRotation = Quaternion.Slerp(jaw.localRotation, _jawRest * Quaternion.Euler(_open * 20f, 0f, 0f), 1f - Mathf.Exp(-30f * Time.deltaTime));
            float glow = _talk > 0f ? 1.25f : .8f;
            foreach (Renderer eye in eyes) eye.transform.localScale = Vector3.one * Mathf.Lerp(eye.transform.localScale.x, .024f * glow, 8f * Time.deltaTime);
        }
    }
}
