using System;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>Something the explorer can look at and use.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public event Action<Interactable> Used;

        /// <summary>What using it would do now, or null when there is nothing to do.</summary>
        public abstract string Prompt(Hands hands);

        public void Use() => Used?.Invoke(this);
    }
}
