using System.Collections.Generic;
using UnityEngine;

namespace ActionPlatformer
{
    public sealed class BruteArmHitbox : MonoBehaviour
    {
        [SerializeField] private Transform _owner;
        [SerializeField] private Transform _leftHand, _rightHand;
        [SerializeField] private Transform _leftForearm, _rightForearm;
        [SerializeField] private float _radius = 0.55f;
        [SerializeField] private LayerMask _targetMask = 4;
        [SerializeField] private LayerMask _wallMask = 1;
        private readonly HashSet<IDamageable> _hit = new HashSet<IDamageable>();
        private readonly Collider[] _overlaps = new Collider[32];
        private Vector3 _previousLeft, _previousRight;
        private float _damage;
        public bool Active { get; private set; }

        public void BeginSwing(float damage)
        {
            _damage = damage; _hit.Clear(); Active = true;
            _previousLeft = _leftHand.position; _previousRight = _rightHand.position;
        }
        public void EndSwing() { Active = false; }
        private void OnDisable() { EndSwing(); }
        // LateUpdate samples after the Animator and the arm-pose bridge have positioned the bones.
        private void LateUpdate()
        {
            if (!Active || _owner == null) return;
            Sample(_previousLeft, _leftHand.position);
            Sample(_previousRight, _rightHand.position);
            Sample(_leftForearm.position, _leftHand.position);
            Sample(_rightForearm.position, _rightHand.position);
            _previousLeft = _leftHand.position; _previousRight = _rightHand.position;
        }
        private void Sample(Vector3 start, Vector3 end)
        {
            Vector3 origin = _owner.position + Vector3.up;
            int count = Physics.OverlapCapsuleNonAlloc(start, end, _radius, _overlaps, _targetMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var collider = _overlaps[i];
                if (collider.transform.IsChildOf(_owner)) continue;
                Vector3 point = collider.ClosestPoint(end);
                Vector3 direction = point - origin; direction.y = 0f;
                if (Vector3.Dot(_owner.forward, direction) < 0f || Physics.Linecast(origin, point, _wallMask, QueryTriggerInteraction.Ignore)) continue;
                foreach (var component in collider.GetComponentsInParent<MonoBehaviour>())
                    if (component is IDamageable target && target.Team != CombatTeam.Enemy && target.IsAlive && _hit.Add(target))
                        target.TakeDamage(_damage, _owner.forward, _owner.gameObject);
            }
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Active ? Color.red : Color.yellow;
            if (_leftHand != null) Gizmos.DrawWireSphere(_leftHand.position, _radius);
            if (_rightHand != null) Gizmos.DrawWireSphere(_rightHand.position, _radius);
        }
    }
}
