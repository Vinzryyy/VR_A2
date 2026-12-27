using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A pedestal with a riddle. Reading it shows the riddle, using it with full hands tries the treasure.</summary>
    public sealed class Pedestal : Interactable
    {
        [SerializeField] private TreasureKind answer;
        [SerializeField, TextArea] private string riddle;
        [SerializeField] private Transform top;
        [SerializeField] private Light glow;
        [SerializeField] private Renderer halo;

        private float _target;

        public TreasureKind Answer => answer;
        public string Riddle => riddle;
        public Transform Top => top;
        public bool IsFilled { get; private set; }

        public override string Prompt(Hands hands) =>
            IsFilled ? null : hands.Held != null ? $"Offer the {hands.Held.Title}" : "Read the riddle";

        public void Fill()
        {
            IsFilled = true;
            _target = 1f;
        }

        private void Update()
        {
            glow.intensity = Mathf.MoveTowards(glow.intensity, _target * 5f, Time.deltaTime * 4f);
            halo.transform.localScale = Vector3.one * Mathf.MoveTowards(halo.transform.localScale.x, _target * 2.2f, Time.deltaTime * 2f);
        }
    }
}
