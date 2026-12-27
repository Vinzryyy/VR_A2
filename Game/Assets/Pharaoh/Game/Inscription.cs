using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Text carved in stone.</summary>
    public sealed class Inscription : Interactable
    {
        [SerializeField, TextArea] private string text;

        public string Text => text;
        public override string Prompt(Hands hands) => "Read the inscription";
    }
}
