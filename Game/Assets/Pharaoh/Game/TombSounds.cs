using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>All sounds that belong to the explorer rather than to a place.</summary>
    public sealed class TombSounds : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private AudioClip take, place, wrong, wood, reveal, arrive, awaken;
        [SerializeField] private AudioSource music;

        private int _lastStep;

        /// <summary>How loud the music of the hall should be. It glides there.</summary>
        public float Music { get; set; }

        private void Update() => music.volume = Mathf.MoveTowards(music.volume, Music, Time.unscaledDeltaTime * .16f);

        public void Arrive() => source.PlayOneShot(arrive, .85f);
        public void Awaken() => source.PlayOneShot(awaken, 1f);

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
