using System;
using UnityEngine;

namespace ActionPlatformer
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerController))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] private float _inputBuffer = 0.4f;
        [SerializeField] private float _attackCooldown = 0.12f;
        [SerializeField] private Transform _slash;
        [SerializeField] private SwordHitbox _swordHitbox;
        [SerializeField] private Transform _weaponSocket;
        [SerializeField] private PlayerWeaponBuild _build;
        [SerializeField] private PlayerMeleeHitbox _contact;
        [SerializeField] private PlayerAnimatorBridge _presentation;
        [Header("Momentum damage")]
        [SerializeField, Min(0f)] private float _bonusStartSpeed = 8f;
        [SerializeField, Min(0f)] private float _bonusMaximumSpeed = 20f;
        [SerializeField, Range(0f, 1f)] private float _maximumDamageBonus = 0.5f;
        public float AttackDamage { get; private set; }
        public float AttackDamageMultiplier { get; private set; } = 1f;
        public static float CalculateMomentumMultiplier(float speed, float startSpeed, float maximumSpeed, float maximumBonus)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed) || float.IsNaN(startSpeed) || float.IsNaN(maximumSpeed) || float.IsNaN(maximumBonus) || maximumSpeed <= startSpeed) return 1f;
            return 1f + Mathf.Clamp01(maximumBonus) * Mathf.Clamp01((Mathf.Max(0f, speed) - Mathf.Max(0f, startSpeed)) / (maximumSpeed - startSpeed));
        }
        private PlayerInputReader _input;
        private PlayerController _motor;
        private PlayerHealth _health;
        private WeaponStats _stats;
        private float _pressedAt=-100f, _startedAt, _readyAt, _bashReadyAt, _duration, _normalized;
        private bool _swinging, _lunged, _bash, _finishPending;
        public bool IsActive => _swinging && _normalized >= Window.x && _normalized <= Window.y;
        public bool IsSwinging => _swinging;
        public bool IsBashing => _swinging && _bash;
        public bool Guarding { get; private set; }
        public bool CanAct => isActiveAndEnabled && _build != null && _build.Current != null && !_input.GameplayBlocked && Time.timeScale > 0f && _health.IsAlive && !_motor.IsDashing;
        public bool CanDefend => CanAct && _motor.IsGrounded;
        private Vector2 Window => _bash ? _build.Current.BashWindow : _build.Current.ContactWindow;
        public event Action SwingStarted;
        private void Awake()
        {
            _input=GetComponent<PlayerInputReader>(); _motor=GetComponent<PlayerController>(); _health=GetComponent<PlayerHealth>();
            if(_slash!=null) _slash.gameObject.SetActive(false);
        }
        private void OnEnable() { _input.AttackPressed += QueueAttack; }
        private void OnDisable() { _input.AttackPressed -= QueueAttack; CancelAttack(); }
        private void QueueAttack() { if(CanAct && !Guarding) _pressedAt=Time.time; }
        public bool TryAttack(bool bash)
        {
            if(!CanAct || _swinging || Time.time<_readyAt || (!bash && Guarding)) return false;
            if(bash && (!CanDefend || !_build.Current.HasShield || Time.time<_bashReadyAt)) return false;
            Guarding=false; _pressedAt=-100f; _bash=bash; _stats=_build.Stats;
            _duration=(bash?_build.Current.Bash.length:_build.Current.Attack.length)/(bash?1f:_stats.Playback);
            _startedAt=Time.time; _normalized=0f; _lunged=false; _finishPending=false; _swinging=true;
            if(bash) _bashReadyAt=Time.time+_stats.BashCooldown;
            _presentation.BeginAttack(bash); _contact.BeginSwing(bash);
            AttackDamageMultiplier = CalculateMomentumMultiplier(_motor.HorizontalVelocity.magnitude, _bonusStartSpeed, _bonusMaximumSpeed, _maximumDamageBonus);
            AttackDamage = (bash ? _build.Current.BashDamage : _stats.Damage) * AttackDamageMultiplier;
            _contact.SetDamageSnapshot(AttackDamage);
            SwingStarted?.Invoke(); return true;
        }
        public void SetGuarding(bool value) { Guarding=value && CanDefend && !_swinging && _build.Current.HasShield; }
        private void Update()
        {
            if(_build==null || _build.Current==null) return;
            if(!CanAct || (_swinging && _bash && !CanDefend)) { CancelAttack(); return; }
            if (!CanDefend) Guarding = false;
            if(_swinging)
            {
                _normalized=Mathf.Clamp01((Time.time-_startedAt)/_duration);
                _presentation.AttackTime(_bash,_normalized);
                if(!_lunged && _normalized>=Window.x)
                {
                    _lunged=true; _motor.AddHorizontalImpulse(transform.forward*(_bash?.6f:_stats.Lunge));
                }
                _finishPending=Time.time-_startedAt>=_duration+_stats.Recovery;
            }
            else if(Time.time-_pressedAt<=_inputBuffer && Time.time>=_readyAt) TryAttack(false);
        }
        private void LateUpdate()
        {
            if(!_swinging) return;
            _contact.Sample(_normalized,Window,_stats);
            if(_finishPending) { _swinging=false; _contact.EndSwing(); _presentation.EndAttack(); _readyAt=Time.time+_attackCooldown; }
        }
        public void CancelAttack()
        {
            _swinging=false; Guarding=false; _pressedAt=-100f; _readyAt=0f; _finishPending=false;
            if(_slash!=null) _slash.gameObject.SetActive(false);
            if(_swordHitbox!=null) _swordHitbox.EndSwing();
            if(_contact!=null) _contact.EndSwing();
            if(_presentation!=null) _presentation.EndAttack();
        }
    }
}
