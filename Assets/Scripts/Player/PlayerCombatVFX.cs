using UnityEngine;

namespace ActionPlatformer
{
    public sealed class PlayerCombatVFX : MonoBehaviour
    {
        [Header("Existing player")]
        [SerializeField] private PlayerMeleeHitbox _hitbox;
        [SerializeField] private PlayerController _motor;
        [SerializeField] private PlayerHealth _health;
        [SerializeField] private PlayerInputReader _input;
        [Header("Impact feedback")]
        [SerializeField] private ParticleSystem _bloodPrefab;
        [SerializeField, Range(1,32)] private int _poolSize = 12;
        [SerializeField, Range(1,32)] private int _bloodParticlesPerHit = 14;
        [Header("Air dash")]
        [SerializeField] private ParticleSystem _dashWind;
        [SerializeField] private Vector3 _dashOffset = new Vector3(0f,1.1f,0f);
        private bool _dashWasActive, _focused = true;
        public bool DashEmitting => _dashWasActive;
        private ParticleSystem[] _bloodPool;
        private int _nextBurst;
        public int BloodBurstsEmitted { get; private set; }
        public int BloodPoolSize => _bloodPool == null ? 0 : _bloodPool.Length;
        private void Awake()
        {
            _bloodPool = new ParticleSystem[Mathf.Clamp(_poolSize,1,32)];
            if (_bloodPrefab == null) return;
            for (int i=0;i<_bloodPool.Length;i++)
            {
                _bloodPool[i] = Instantiate(_bloodPrefab,transform);
                _bloodPool[i].Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
        private void OnEnable()
        {
            _hitbox.HitConfirmed += EmitBlood;
            _input.Cleared += ClearEffects;
            _health.Died += ClearEffects;
            _motor.Teleported += ClearEffects;
        }
        private void OnDisable()
        {
            _hitbox.HitConfirmed -= EmitBlood;
            _input.Cleared -= ClearEffects;
            _health.Died -= ClearEffects;
            _motor.Teleported -= ClearEffects;
            ClearEffects();
        }
        private void LateUpdate()
        {
            if (_dashWind == null) return;
            bool active = _focused && _health.IsAlive && !_input.GameplayBlocked && _motor.IsDashing;
            if (active)
            {
                Vector3 direction = _motor.HorizontalVelocity.normalized;
                if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
                _dashWind.transform.SetPositionAndRotation(transform.TransformPoint(_dashOffset),Quaternion.LookRotation(-direction));
                if (!_dashWasActive) _dashWind.Play(true);
            }
            else if (_dashWasActive) _dashWind.Stop(true,ParticleSystemStopBehavior.StopEmitting);
            _dashWasActive = active;
        }
        private void OnApplicationFocus(bool focused)
        {
            _focused = focused;
            if (!focused) ClearEffects();
        }
        private void EmitBlood(Vector3 position, Vector3 direction)
        {
            if (_bloodPool == null || _bloodPool.Length == 0) return;
            var burst = _bloodPool[_nextBurst];
            _nextBurst = (_nextBurst+1)%_bloodPool.Length;
            if (burst == null) return;
            burst.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            burst.transform.SetPositionAndRotation(position,Quaternion.LookRotation(direction.sqrMagnitude>0.001f?direction:transform.forward));
            burst.Play(true);
            burst.Emit(_bloodParticlesPerHit);
            BloodBurstsEmitted++;
        }
        public void ClearEffects()
        {
            _dashWasActive = false;
            if (_dashWind != null) _dashWind.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_bloodPool == null) return;
            foreach (var burst in _bloodPool) if (burst != null) burst.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
