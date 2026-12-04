using System.Collections.Generic;
using UnityEngine;

namespace ActionPlatformer
{
    public sealed class PlayerMeleeHitbox : MonoBehaviour
    {
        [SerializeField] private PlayerWeaponBuild _build;
        [SerializeField] private LayerMask _targetMask = 4, _wallMask = 1;
        [SerializeField] private int _maxSubsteps = 16;
        private readonly Collider[] _overlaps = new Collider[128];
        private readonly HashSet<IDamageable> _hit = new HashSet<IDamageable>();
        private Vector3 _previousBase, _previousTip;
        private float _previousTime;
        private bool _bash, _sampling;
        private float _damage;
        public bool Active { get; private set; }
        public float DamageSnapshot => _damage;
        public void SetDamageSnapshot(float damage) { _damage = Mathf.Max(0f, damage); }
        public int HitsThisSwing => _hit.Count;
        public event System.Action<Vector3, Vector3> HitConfirmed;
        public void BeginSwing(bool bash)
        {
            _hit.Clear(); _bash = bash; _sampling = true; _previousTime = 0f; Active = false;
            _damage = bash ? _build.Current.BashDamage : _build.Stats.Damage;
            _previousBase = Base.position; _previousTip = Tip.position;
        }
        private Transform Base => _bash ? _build.ShieldBase : _build.ContactBase;
        private Transform Tip => _bash ? _build.ShieldTip : _build.ContactTip;
        public void EndSwing() { Active = false; _sampling = false; }
        private void OnDisable() { EndSwing(); }
        public void Sample(float normalized, Vector2 window, WeaponStats stats)
        {
            if (!_sampling || Base == null || Tip == null) return;
            Vector3 b = Base.position, t = Tip.position;
            if (!_bash && stats.ExtraReach > 0f) t += (t - b).normalized * stats.ExtraReach;
            float low = Mathf.Max(_previousTime, window.x), high = Mathf.Min(normalized, window.y);
            Active = normalized >= window.x && normalized <= window.y;
            if (high >= low && normalized > _previousTime)
            {
                float span = normalized - _previousTime;
                var b0 = Vector3.Lerp(_previousBase, b, (low - _previousTime) / span);
                var t0 = Vector3.Lerp(_previousTip, t, (low - _previousTime) / span);
                var b1 = Vector3.Lerp(_previousBase, b, (high - _previousTime) / span);
                var t1 = Vector3.Lerp(_previousTip, t, (high - _previousTime) / span);
                int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(Vector3.Distance(b0,b1),Vector3.Distance(t0,t1)) / Mathf.Max(.05f,stats.Radius)),1,_maxSubsteps);
                for (int i=0;i<=steps;i++) Contact(Vector3.Lerp(b0,b1,(float)i/steps),Vector3.Lerp(t0,t1,(float)i/steps),stats);
            }
            _previousBase = b; _previousTip = t; _previousTime = normalized;
        }
        private void Contact(Vector3 start, Vector3 end, WeaponStats stats)
        {
            float radius = _bash ? 0.25f : stats.Radius;
            int count = Physics.OverlapCapsuleNonAlloc(start,end,radius,_overlaps,_targetMask,QueryTriggerInteraction.Ignore);
            Vector3 origin = transform.position + Vector3.up;
            for (int i=0;i<count;i++)
            {
                var collider = _overlaps[i];
                if(collider.transform.IsChildOf(transform)) continue;
                Vector3 point = collider.ClosestPoint((start+end)*.5f), flat = point-origin; flat.y=0f;
                if(flat.sqrMagnitude>.01f && Vector3.Angle(transform.forward,flat) > (_bash?120f:_build.Current.Arc)*.5f) continue;
                if(Physics.Linecast(origin,point,_wallMask,QueryTriggerInteraction.Ignore)) continue;
                foreach(var component in collider.GetComponentsInParent<MonoBehaviour>())
                {
                    if(!(component is IDamageable target) || target.Team==CombatTeam.Player || !target.IsAlive || !_hit.Add(target)) continue;
                    var enemy = component as EnemyController;
                    float previousHealth = enemy != null ? enemy.Health : 0f;
                    Vector3 hitPoint = collider.ClosestPoint(origin);
                    Vector3 hitDirection = transform.forward;
                    target.TakeDamage(_damage,hitDirection,gameObject);
                    if (enemy != null && enemy.Health < previousHealth) HitConfirmed?.Invoke(hitPoint,hitDirection);
                    if(target.IsAlive && enemy != null) Impact(enemy,collider,_bash?stats.BashKnockback:stats.Knockback);
                }
            }
        }
        private void Impact(EnemyController enemy, Collider collider, float multiplier)
        {
            // Existing enemy damage has no knockback implementation. Keep this bounded displacement player-owned.
            float distance = Mathf.Clamp(0.3f*multiplier,0f,0.65f);
            Vector3 direction = transform.forward;
            float radius = Mathf.Min(collider.bounds.extents.x,collider.bounds.extents.z);
            if(Physics.SphereCast(collider.bounds.center,Mathf.Max(.1f,radius),direction,out var hit,distance,_wallMask,QueryTriggerInteraction.Ignore)) distance=Mathf.Max(0f,hit.distance-.05f);
            var agent = enemy.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if(agent!=null && agent.enabled && agent.isOnNavMesh) agent.Move(direction*distance);
            else enemy.transform.position += direction*distance;
        }
    }
}
