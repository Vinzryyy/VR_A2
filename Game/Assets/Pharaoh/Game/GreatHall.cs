using System.Collections;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>The hall wakes up when the seal is whole: the sun breaks in, the kings open their eyes, the ground shakes.</summary>
    public sealed class GreatHall : MonoBehaviour
    {
        [SerializeField] private Renderer shaft;
        [SerializeField] private Light sun;
        [SerializeField] private Light bounce;
        [SerializeField] private Renderer[] eyes;
        [SerializeField] private TorchLights torches;
        [SerializeField] private Transform head;

        /// <summary>From the last piece until the door starts to move. The last chord of the music falls here.</summary>
        public const float Seconds = 7.2f;

        private static readonly int Tint = Shader.PropertyToID("_Color");
        private float _shake;

        private void Start()
        {
            foreach (Renderer eye in eyes) eye.transform.localScale = Vector3.zero;
        }

        public void Awaken() => StartCoroutine(Wake());

        private IEnumerator Wake()
        {
            Color dim = shaft.material.GetColor(Tint);
            float day = sun.intensity, echo = bounce.intensity;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Seconds)
            {
                float k = t * t;
                shaft.material.SetColor(Tint, dim * (1f + 1.5f * k));
                sun.intensity = day * (1f + 1.2f * k);
                bounce.intensity = echo * (1f + 2.2f * k);
                torches.Blaze = 1f + .9f * k;
                float open = Mathf.SmoothStep(0f, .62f, Mathf.InverseLerp(.62f, .95f, t));
                foreach (Renderer eye in eyes) eye.transform.localScale = Vector3.one * open;
                _shake = .10f + .5f * k;
                yield return null;
            }

            // The door grinds open for five more seconds, then the hall comes to rest.
            for (float t = 0f; t < 1f; t += Time.deltaTime / 5.5f)
            {
                _shake = .6f * (1f - t);
                torches.Blaze = Mathf.Lerp(1.9f, 1.35f, t);
                yield return null;
            }

            _shake = 0f;
        }

        private void LateUpdate()
        {
            if (_shake <= 0f || Time.timeScale <= 0f) return;
            float t = Time.time * 13f;
            head.localRotation *= Quaternion.Euler((Mathf.PerlinNoise(t, 0f) - .5f) * _shake * 2f, (Mathf.PerlinNoise(0f, t) - .5f) * _shake * 2f, (Mathf.PerlinNoise(t, t) - .5f) * _shake);
        }
    }
}
