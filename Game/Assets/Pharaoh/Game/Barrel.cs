using System.Collections;
using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>One of the nine barrels. Using it tips it over.</summary>
    public sealed class Barrel : Interactable
    {
        [SerializeField] private Sign sign;
        [SerializeField] private ParticleSystem dust;

        private bool _open;

        public Sign Sign => sign;
        public override string Prompt(Hands hands) => _open ? null : "Tip the barrel over";

        public void Tip()
        {
            _open = true;
            dust.Play();
            StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            Quaternion from = transform.rotation;
            Vector3 stand = transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / .7f)
            {
                float k = t * t;
                transform.SetPositionAndRotation(stand + Vector3.up * (.32f * k), from * Quaternion.Euler(-90f * k, 0f, 0f));
                yield return null;
            }
        }
    }
}
