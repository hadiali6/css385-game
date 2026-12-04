using UnityEngine;

namespace ActionPlatformer
{
    [DefaultExecutionOrder(100)]
    public class DungeonSkeletonAnimatorBridge : MonoBehaviour
    {
        [SerializeField] protected EnemyController _enemy;
        [SerializeField] protected Animator _animator;
        [SerializeField] protected UnityEngine.AI.NavMeshAgent _agent;
        [SerializeField] private bool _hasDamageClip;
        private int _lastRevision = -1;
        private string _lastState;
        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly int Walk = Animator.StringToHash("Walk");
        private static readonly int Run = Animator.StringToHash("Run");
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int Damage = Animator.StringToHash("Damage");
        protected virtual void OnEnable()
        {
            _lastState = null; _lastRevision = -1;
            if (_animator == null) return;
            _animator.Rebind(); _animator.applyRootMotion = false;
            _animator.speed = 1f;
            _animator.Play(Idle, 0, 0f); _animator.Update(0f);
        }
        private void Update()
        {
            if (_enemy == null || _animator == null || !_animator.isActiveAndEnabled) return;
            bool sequence = _enemy.HasAnimatedAttack &&
                (_enemy.State == EnemyState.Windup || _enemy.State == EnemyState.Attack ||
                 (_enemy.State == EnemyState.Cooldown && _lastState == "Attack"));
            if (sequence)
            {
                _animator.speed = 0f;
                _animator.Play(Attack, 0, _enemy.AttackNormalizedTime);
                _lastState = "Attack"; _lastRevision = _enemy.PresentationRevision;
                return;
            }
            float velocity = _agent != null && _agent.enabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0f;
            bool moving = velocity > 0.1f && (_enemy.State == EnemyState.Patrol || _enemy.State == EnemyState.Chase);
            string state = _enemy.State == EnemyState.Stagger && _hasDamageClip ? "Damage" :
                moving ? (_enemy.State == EnemyState.Patrol ? "Walk" : "Run") : "Idle";
            int hash = state == "Walk" ? Walk : state == "Run" ? Run : state == "Damage" ? Damage : Idle;
            if (state != _lastState || (_enemy.PresentationRevision != _lastRevision && _enemy.State == EnemyState.Idle))
                _animator.CrossFadeInFixedTime(hash, 0.08f, 0, 0f);
            _animator.speed = _enemy.State == EnemyState.Dead || (_enemy.State == EnemyState.Stagger && !_hasDamageClip) ? 0f :
                moving ? Mathf.Clamp(velocity / (_enemy.AttackProfile != null ? _enemy.AttackProfile.PatrolSpeed : 1.5f), 0.75f, 1.6f) : 1f;
            _lastState = state; _lastRevision = _enemy.PresentationRevision;
        }
        protected virtual void OnDisable()
        {
            _lastState = null;
            if (_animator != null) _animator.speed = 1f;
        }
    }
}
