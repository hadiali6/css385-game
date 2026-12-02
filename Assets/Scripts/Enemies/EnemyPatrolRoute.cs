using UnityEngine;

namespace ActionPlatformer
{
    [DisallowMultipleComponent]
    public sealed class EnemyPatrolRoute : MonoBehaviour
    {
        [Header("Ordered Scene Waypoints")]
        [SerializeField] private Transform[] _waypoints = new Transform[0];
        [SerializeField, Min(0f)] private float _idleDuration = 1.5f;
        [SerializeField, Min(0.05f)] private float _arrivalDistance = 0.35f;
        public int Count => _waypoints == null ? 0 : _waypoints.Length;
        public float IdleDuration => _idleDuration;
        public float ArrivalDistance => _arrivalDistance;

        public bool TryGetWaypoint(int index, out Vector3 position)
        {
            position = transform.position;
            if (Count == 0) return false;
            index = ((index % Count) + Count) % Count;
            if (_waypoints[index] == null) return false;
            position = _waypoints[index].position;
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < Count; i++)
            {
                if (!TryGetWaypoint(i, out var point)) continue;
                Gizmos.DrawWireSphere(point, _arrivalDistance);
                if (TryGetWaypoint(i + 1, out var next)) Gizmos.DrawLine(point, next);
            }
        }
    }
}
