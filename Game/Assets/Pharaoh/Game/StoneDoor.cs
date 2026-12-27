using System.Collections;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A heavy slab that shakes loose, then rises into the ceiling.</summary>
    public sealed class StoneDoor : MonoBehaviour
    {
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private AudioSource rumble;
        [SerializeField] private float height = 4.2f;
        [SerializeField] private float seconds = 5f;

        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            StartCoroutine(Rise());
        }

        private IEnumerator Rise()
        {
            Vector3 closed = transform.position;
            rumble.Play();
            dust.Play();
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float shake = Mathf.Sin(t * 260f) * .012f * (1f - t);
                transform.position = closed + new Vector3(shake, height * Mathf.SmoothStep(0f, 1f, Mathf.Max(0f, t - .12f) / .88f), shake);
                yield return null;
            }

            transform.position = closed + Vector3.up * height;
            dust.Stop();
        }
    }
}
