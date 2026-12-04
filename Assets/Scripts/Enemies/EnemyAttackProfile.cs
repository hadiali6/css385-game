using UnityEngine;

namespace ActionPlatformer
{
    [CreateAssetMenu(menuName = "Action Platformer/Enemy Attack Profile")]
    public sealed class EnemyAttackProfile : ScriptableObject
    {
        [Header("Authentic Animation")]
        [SerializeField] private AnimationClip _clip;
        [SerializeField, Min(0.1f)] private float _playbackRate = 1f;
        [SerializeField, Range(0.01f, 0.95f)] private float _contactStart = 0.4f;
        [SerializeField, Range(0.02f, 0.99f)] private float _contactEnd = 0.6f;
        [SerializeField, Min(0f)] private float _extraRecovery = 0.4f;
        [Header("Gameplay")]
        [SerializeField, Min(0.1f)] private float _reach = 2f;
        [SerializeField, Min(0f)] private float _damage = 14f;
        [SerializeField, Min(0f)] private float _stepSpeed;
        [SerializeField, Range(0f, 1f)] private float _commitFraction = 0.65f;
        [SerializeField, Range(-75f, 75f)] private float _attackFacingOffset;
        public float AttackFacingOffset => _attackFacingOffset;
        [SerializeField, Min(0.1f)] private float _patrolSpeed = 1.5f;
        public AnimationClip Clip => _clip;
        public float Duration => _clip != null ? _clip.length / Mathf.Max(0.1f, _playbackRate) : 1f;
        public float Windup => Duration * _contactStart;
        public float Active => Duration * (_contactEnd - _contactStart);
        public float Recovery => Duration * (1f - _contactEnd) + _extraRecovery;
        public float Reach => _reach;
        public float Damage => _damage;
        public float StepSpeed => _stepSpeed;
        public float CommitFraction => _commitFraction;
        public float PatrolSpeed => _patrolSpeed;
        public float NormalizedTime(float elapsed) => Mathf.Clamp01(elapsed / Duration);
        public bool IsContact(float elapsed) => elapsed >= Windup && elapsed < Windup + Active;
        private void OnValidate()
        {
            _contactStart = Mathf.Clamp(_contactStart, 0.01f, 0.95f);
            _contactEnd = Mathf.Clamp(_contactEnd, _contactStart + 0.01f, 0.99f);
            _playbackRate = Mathf.Max(0.1f, _playbackRate);
        }
    }
}
