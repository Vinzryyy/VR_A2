using System.Collections;
using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A floor plate that wants the golden scarab.</summary>
    public sealed class PressurePlate : Interactable
    {
        [SerializeField] private Sign sign;
        [SerializeField] private Transform plate;
        [SerializeField] private GameObject scarab;

        public Sign Sign => sign;

        /// <summary>Set by the game while the explorer holds the scarab.</summary>
        public bool WantsScarab { get; set; }

        public override string Prompt(Hands hands) => WantsScarab ? "Lay the scarab on the plate" : null;

        public void Press(bool right) => StartCoroutine(Sink(right));

        private IEnumerator Sink(bool stay)
        {
            scarab.SetActive(true);
            yield return Move(-.07f, .5f);
            if (stay) yield break;
            yield return new WaitForSeconds(.35f);
            yield return Move(0f, .12f);
            scarab.SetActive(false);
        }

        private IEnumerator Move(float depth, float seconds)
        {
            Vector3 from = plate.localPosition, to = new(from.x, depth, from.z);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                plate.localPosition = Vector3.Lerp(from, to, t);
                yield return null;
            }

            plate.localPosition = to;
        }
    }
}
