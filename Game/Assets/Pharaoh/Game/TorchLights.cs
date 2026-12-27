using System;
using System.Linq;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Flickers every torch and gives real shadows only to the closest ones, which keeps the frame rate high.</summary>
    public sealed class TorchLights : MonoBehaviour
    {
        [SerializeField] private Light[] lights;
        [SerializeField] private Light[] others;
        [SerializeField] private Transform viewer;
        [SerializeField] private int shadowed = 3;
        [SerializeField] private float visibleDistance = 34f;

        /// <summary>1 is normal. The awakening turns every fire up for a while.</summary>
        public float Blaze { get; set; } = 1f;

        private float[] _strength;
        private float _nextSort;

        /// <summary>A browser can only draw this many lights at once, so the farthest ones wait.</summary>
        private const int BrowserBudget = 30;

        private void Awake()
        {
            _strength = lights.Select(l => l.intensity).ToArray();
            if (!Platform.IsBrowser) return;
            shadowed = 2;
            // Light goes through walls, so far torches would use up the few places each block has.
            foreach (Light light in lights) light.range *= .68f;
            foreach (Light light in others.Where(l => l.type == LightType.Point)) light.range *= .85f;
        }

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

            if (!Platform.IsBrowser) return;
            float Gap(Light l) => Vector3.Distance(l.transform.position, eye) - l.range;
            int place = 0;
            foreach (Light one in lights.Concat(others).Where(l => l.gameObject.activeInHierarchy).OrderBy(Gap)) one.enabled = place++ < BrowserBudget;
        }
    }
}
