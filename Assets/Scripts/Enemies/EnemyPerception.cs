using UnityEngine;

namespace ActionPlatformer
{
    [DisallowMultipleComponent]
    public sealed class EnemyPerception : MonoBehaviour
    {
        [Header("Vision")]
        [SerializeField, Min(0.1f)] private float _sightDistance = 18f;
        [SerializeField, Range(1f, 360f)] private float _fieldOfView = 120f;
        [SerializeField, Min(0f)] private float _eyeHeight = 1.4f;
        [SerializeField, Min(0f)] private float _targetBodyHeight = 1f;
        [SerializeField, Min(0.02f)] private float _interval = 0.15f;
        [Tooltip("Solid dungeon geometry and gates. Character colliders are ignored explicitly.")]
        [SerializeField] private LayerMask _occlusionMask = 1;
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        public float Interval => _interval;
        public Vector3 EyePosition => transform.position + Vector3.up * _eyeHeight;
        public Vector3 TargetPoint(Transform target) => target.position + Vector3.up * _targetBodyHeight;

        public static bool IsWithinVision(Vector3 origin, Vector3 forward, Vector3 point, float distance, float fieldOfView)
        {
            Vector3 offset = point - origin;
            if (offset.sqrMagnitude > distance * distance) return false;
            offset.y = 0f; forward.y = 0f;
            if (offset.sqrMagnitude < 0.0001f) return true;
            if (forward.sqrMagnitude < 0.0001f) return false;
            return Vector3.Dot(forward.normalized, offset.normalized) >= Mathf.Cos(fieldOfView * 0.5f * Mathf.Deg2Rad) - 0.00001f;
        }

        public bool CanSee(Transform target)
        {
            if (target == null) return false;
            Vector3 point = TargetPoint(target);
            return IsWithinVision(EyePosition, transform.forward, point, _sightDistance, _fieldOfView)
                && HasLineOfSight(target, point);
        }

        public bool HasLineOfSight(Transform target, Vector3 point)
        {
            Vector3 offset = point - EyePosition;
            float distance = offset.magnitude;
            if (distance < 0.0001f) return true;
            int count = Physics.RaycastNonAlloc(EyePosition, offset / distance, _hits, distance, _occlusionMask, QueryTriggerInteraction.Ignore);
            // A saturated buffer is conservatively occluded, never a reason to see through walls.
            if (count == _hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Transform hit = _hits[i].transform;
                if (hit == null || hit.IsChildOf(transform) || (target != null && hit.IsChildOf(target))) continue;
                return false;
            }
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 left = Quaternion.AngleAxis(-_fieldOfView * 0.5f, Vector3.up) * transform.forward;
            Vector3 right = Quaternion.AngleAxis(_fieldOfView * 0.5f, Vector3.up) * transform.forward;
            Gizmos.DrawLine(EyePosition, EyePosition + left * _sightDistance);
            Gizmos.DrawLine(EyePosition, EyePosition + right * _sightDistance);
            Vector3 previous = EyePosition + left * _sightDistance;
            const int segments = 24;
            for (int i = 1; i <= segments; i++)
            {
                Vector3 next = EyePosition + Quaternion.AngleAxis(Mathf.Lerp(-_fieldOfView * 0.5f, _fieldOfView * 0.5f, (float)i / segments), Vector3.up) * transform.forward * _sightDistance;
                Gizmos.DrawLine(previous, next); previous = next;
            }
        }
    }
}
