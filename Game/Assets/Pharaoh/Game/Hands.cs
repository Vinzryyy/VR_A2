using System.Collections;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Carries one treasure at a time in front of the camera.</summary>
    public sealed class Hands : MonoBehaviour
    {
        [SerializeField] private Transform grip;

        private const float HeldScale = .27f;

        public Treasure Held { get; private set; }

        public void Take(Treasure treasure)
        {
            if (Held != null)
            {
                StopAllCoroutines();
                Held.ReturnHome();
            }

            Held = treasure;
            treasure.SetTouchable(false);
            StartCoroutine(Fly(treasure.transform, grip, HeldScale, .45f));
        }

        public void PlaceOn(Transform top)
        {
            Treasure treasure = Held;
            Held = null;
            StopAllCoroutines();
            treasure.PutOn(top);
            StartCoroutine(Fly(treasure.transform, top, 1f, .7f));
        }

        private static IEnumerator Fly(Transform item, Transform target, float scale, float seconds)
        {
            Vector3 from = item.position, size = item.localScale;
            Quaternion turn = item.rotation;
            item.SetParent(null, true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                item.SetPositionAndRotation(Vector3.Lerp(from, target.position, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .12f),
                    Quaternion.Slerp(turn, target.rotation, k));
                item.localScale = Vector3.Lerp(size, Vector3.one * scale, k);
                yield return null;
            }

            item.SetParent(target, false);
            item.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            item.localScale = Vector3.one * scale;
        }
    }
}
