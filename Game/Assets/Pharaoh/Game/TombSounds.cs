using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>All sounds that belong to the explorer rather than to a place.</summary>
    public sealed class TombSounds : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private AudioClip take, place, wrong, wood, reveal;

        private int _lastStep;

        public void Step()
        {
            _lastStep = (_lastStep + Random.Range(1, steps.Length)) % steps.Length;
            source.PlayOneShot(steps[_lastStep], Random.Range(.28f, .4f));
        }

        public void Take() => source.PlayOneShot(take, .7f);
        public void Place() => source.PlayOneShot(place, .9f);
        public void Wrong() => source.PlayOneShot(wrong, .8f);
        public void Wood() => source.PlayOneShot(wood, .9f);
        public void Reveal() => source.PlayOneShot(reveal, .9f);
    }
}
