using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    public sealed class FlameBowl : Interactable
    {
        [SerializeField] private Sign sign;
        [SerializeField] private GameObject fire;

        public Sign Sign => sign;
        public override string Prompt => fire.activeSelf ? null : "Light the azure flame";

        public void SetLit(bool lit) => fire.SetActive(lit);
    }
}
