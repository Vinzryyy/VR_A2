using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>A glowing sign whose look can change.</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class SignMark : MonoBehaviour
    {
        public void Show(Material material) => GetComponent<Renderer>().sharedMaterial = material;
    }
}
