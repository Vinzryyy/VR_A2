using System.Collections.Generic;
using Pharaoh.Core;
using UnityEngine;

namespace Pharaoh.Game
{
    /// <summary>The shining light. It flies along the shortest way and waits when the explorer falls behind.</summary>
    public sealed class GuideLight : MonoBehaviour
    {
        [SerializeField] private float speed = 5.5f;
        [SerializeField] private float leash = 7f;

        private readonly Queue<Vector3> _way = new();
        private Transform _follower;

        public bool IsGuiding { get; private set; }

        public void Lead(TombMap map, Transform follower, Vector3 target)
        {
            _follower = follower;
            _way.Clear();
            Vector3 start = follower.position + follower.forward * 1.2f;
            foreach (Cell cell in map.Path(TombGrid.ToCell(follower.position), TombGrid.ToCell(target))) _way.Enqueue(TombGrid.ToWorld(cell));
            if (_way.Count > 1) _way.Dequeue();
            _way.Enqueue(target);
            if (!IsGuiding) transform.position = new Vector3(start.x, 1.5f, start.z);
            IsGuiding = true;
            gameObject.SetActive(true);
        }

        public void Stop()
        {
            IsGuiding = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsGuiding) return;
            Vector3 position = transform.position;
            float height = 1.55f + Mathf.Sin(Time.time * 1.7f) * .14f;
            bool waiting = Vector3.Distance(position, _follower.position) > leash;
            if (_way.Count > 0 && !waiting)
            {
                Vector3 next = _way.Peek();
                next.y = position.y;
                position = Vector3.MoveTowards(position, next, speed * Time.deltaTime);
                if ((position - next).sqrMagnitude < .05f) _way.Dequeue();
            }

            position.y = Mathf.Lerp(position.y, height, 3f * Time.deltaTime);
            transform.position = position;
        }
    }
}
