using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>One of the five treasures. It remembers where it was found so it can be sent back.</summary>
    public sealed class Treasure : Interactable
    {
        [SerializeField] private TreasureKind kind;
        [SerializeField] private string title;
        [SerializeField] private Collider touch;

        private Transform _home;
        private Vector3 _homePosition;

        public TreasureKind Kind => kind;
        public string Title => title;
        public bool IsPlaced { get; private set; }

        private void Awake() => (_home, _homePosition) = (transform.parent, transform.position);

        public override string Prompt(Hands hands) => IsPlaced ? null : $"Take the {title}";

        public void SetTouchable(bool value) => touch.enabled = value;

        public void ReturnHome()
        {
            transform.SetParent(_home);
            transform.SetPositionAndRotation(_homePosition, _home.rotation);
            transform.localScale = Vector3.one;
            SetTouchable(true);
        }

        public void PutOn(Transform place)
        {
            IsPlaced = true;
            transform.SetParent(place);
            transform.localScale = Vector3.one;
        }
    }
}
