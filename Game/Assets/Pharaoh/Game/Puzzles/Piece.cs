using System.Collections;
using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A piece of the sun seal. It rises from its pedestal once the puzzle of its room is solved.</summary>
    public sealed class Piece : Interactable
    {
        [SerializeField] private PuzzleKind kind;
        [SerializeField] private Transform look;
        [SerializeField] private Collider touch;

        public PuzzleKind Kind => kind;
        public bool IsVisible => look.gameObject.activeSelf;
        public override string Prompt => IsVisible ? "Take the piece of the seal" : null;

        private void Awake()
        {
            look.gameObject.SetActive(false);
            touch.enabled = false;
        }

        public void Reveal()
        {
            look.gameObject.SetActive(true);
            touch.enabled = true;
            StartCoroutine(Rise());
        }

        public void Take()
        {
            touch.enabled = false;
            look.gameObject.SetActive(false);
        }

        private IEnumerator Rise()
        {
            Vector3 up = look.localPosition;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                look.localPosition = up + Vector3.down * (.5f * (1f - k));
                look.localScale = Vector3.one * k;
                yield return null;
            }

            look.localPosition = up;
            look.localScale = Vector3.one;
        }

        private void Update()
        {
            if (IsVisible) look.Rotate(0f, 45f * Time.deltaTime, 0f, Space.World);
        }
    }
}
