using System;
using System.Linq;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Flickers every torch and gives real shadows only to the closest ones, which keeps the frame rate high.</summary>
    public sealed class TorchLights : MonoBehaviour
    {
        [SerializeField] private Light[] lights;
        [SerializeField] private Transform viewer;
        [SerializeField] private int shadowed = 3;
        [SerializeField] private float visibleDistance = 34f;

        /// <summary>1 is normal. The awakening turns every fire up for a while.</summary>
        public float Blaze { get; set; } = 1f;

        private float[] _strength;
        private float _nextSort;

        private void Awake() => _strength = lights.Select(l => l.intensity).ToArray();

        private void Update()
        {
            for (int i = 0; i < lights.Length; i++)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 5.5f, i * 7.3f) * .30f + Mathf.PerlinNoise(Time.time * 17f, i * 3.1f) * .10f;
                lights[i].intensity = _strength[i] * Blaze * (.80f + flicker);
            }

            if (Time.time < _nextSort) return;
            _nextSort = Time.time + .3f;
            Vector3 eye = viewer.position;
            Light[] sorted = lights.OrderBy(l => (l.transform.position - eye).sqrMagnitude).ToArray();
            for (int i = 0; i < sorted.Length; i++)
            {
                sorted[i].shadows = i < shadowed ? LightShadows.Soft : LightShadows.None;
                sorted[i].enabled = (sorted[i].transform.position - eye).sqrMagnitude < visibleDistance * visibleDistance;
            }
        }
    }
}
