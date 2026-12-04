using UnityEngine;

namespace ActionPlatformer
{
    public sealed class LevelSpawnSafety : MonoBehaviour
    {
        [SerializeField] private CharacterController _capsule;
        [SerializeField] private Transform[] _safeAnchors;
        [SerializeField] private float[] _exitPlanes;
        [SerializeField] private LayerMask _geometryMask = 1;
        [SerializeField, Min(1f)] private float _supportDistance = 14f;
        [SerializeField, Min(0.01f)] private float _contactTolerance = 0.04f;
        public int ProgressBand(float z)
        {
            int band = 0;
            if (_exitPlanes != null) foreach (float plane in _exitPlanes) if (z > plane) band++;
            return band;
        }
        public bool IsSafe(Vector3 position, Quaternion rotation)
        {
            if (_capsule == null || !Finite(position.x) || !Finite(position.y) || !Finite(position.z)) return false;
            float radius = Mathf.Max(0.01f, _capsule.radius - _contactTolerance);
            Vector3 center = position + rotation * _capsule.center;
            float half = Mathf.Max(0f, _capsule.height * 0.5f - _capsule.radius);
            if (Physics.CheckCapsule(center + Vector3.up * half, center - Vector3.up * half,
                radius, _geometryMask, QueryTriggerInteraction.Ignore)) return false;
            // A clear airborne save remains valid if supported below; do not ground-snap legitimate air combat.
            Vector3 feet = position + Vector3.up * (_capsule.center.y - _capsule.height * .5f + .15f);
            return Physics.Raycast(feet, Vector3.down, out var hit, _supportDistance, _geometryMask,
                QueryTriggerInteraction.Ignore) && hit.normal.y >= .55f;
        }
        public bool TryResolve(Vector3 position, Quaternion rotation, out Vector3 resolved, out Quaternion facing)
        {
            resolved = position; facing = rotation;
            if (IsSafe(position, rotation)) return true;
            int band = ProgressBand(position.z);
            float nearest = float.PositiveInfinity;
            if (_safeAnchors == null) return false;
            foreach (var anchor in _safeAnchors)
            {
                if (anchor == null || ProgressBand(anchor.position.z) != band || !IsSafe(anchor.position, anchor.rotation)) continue;
                float distance = (anchor.position - position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance; resolved = anchor.position; facing = anchor.rotation;
            }
            return !float.IsPositiveInfinity(nearest);
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
