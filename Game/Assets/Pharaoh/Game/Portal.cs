using System;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>The way out. Walking into it ends the game.</summary>
    public sealed class Portal : MonoBehaviour
    {
        public event Action Entered;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<Explorer>() != null) Entered?.Invoke();
        }
    }
}
