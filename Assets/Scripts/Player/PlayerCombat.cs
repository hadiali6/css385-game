using System;
using System.Collections.Generic;
using UnityEngine;

namespace ActionPlatformer
{
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerController))]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [Serializable]
        private struct Swing
        {
            public float windup, active, recovery, damage, lunge;
            public Swing(float w, float a, float r, float d, float l) { windup=w; active=a; recovery=r; damage=d; lunge=l; }
        }
        [SerializeField] private Swing[] _swings = { new Swing(0.12f,0.12f,0.2f,10f,2f) };
        [SerializeField] private float _inputBuffer = 0.4f;
        [SerializeField] private float _attackCooldown = 0.3f;
        [SerializeField] private Vector3 _hitOffset = new Vector3(0f,1f,1.2f);
        [SerializeField] private float _hitRadius = 0.85f;
        [SerializeField] private LayerMask _hitMask = ~0;
        [SerializeField] private Transform _slash;
        [SerializeField] private SwordHitbox _swordHitbox;
        [SerializeField] private Transform _weaponSocket;
        private Quaternion _weaponRest;
        private PlayerInputReader _input;
        private PlayerController _motor;
        private readonly HashSet<IMeleeDamageable> _hitTargets = new HashSet<IMeleeDamageable>();
        private float _pressedAt=-100f, _startedAt, _readyAt;
        private bool _swinging, _lunged;
        public bool IsActive => _swinging && Time.time-_startedAt >= _swings[0].windup && Time.time-_startedAt < _swings[0].windup+_swings[0].active;
        public event Action SwingStarted;

        private void Awake() { _input=GetComponent<PlayerInputReader>(); _motor=GetComponent<PlayerController>(); if (_slash != null) _slash.gameObject.SetActive(false); if (_weaponSocket != null) _weaponRest=_weaponSocket.localRotation; }
        private void OnEnable() { _input.AttackPressed += QueueAttack; }
        private void OnDisable() { _input.AttackPressed -= QueueAttack; CancelAttack(); }
        private void QueueAttack() { _pressedAt=Time.time; }
        private void Update()
        {
            if (_swings == null || _swings.Length == 0) return;
            if (_swinging)
            {
                Swing swing=_swings[0]; float elapsed=Time.time-_startedAt;
                if (IsActive)
                {
                    if (!_lunged)
                    {
                        _motor.AddHorizontalImpulse(transform.forward*swing.lunge); _lunged=true;
                        if (_swordHitbox != null) _swordHitbox.BeginSwing(swing.damage);
                    }
                    if (_weaponSocket != null) _weaponSocket.localRotation=_weaponRest*Quaternion.Euler(0f,Mathf.Lerp(-65f,65f,Mathf.Clamp01((elapsed-swing.windup)/swing.active)),0f);
                    if (_swordHitbox != null) _swordHitbox.Sample();
                    if (_slash != null)
                    {
                        _slash.gameObject.SetActive(true);
                        float phase=Mathf.Clamp01((elapsed-swing.windup)/swing.active);
                        _slash.localPosition=_hitOffset;
                        _slash.localRotation=Quaternion.Euler(0f,Mathf.Lerp(-65f,65f,phase),20f);
                    }
                    if (_swordHitbox == null) foreach (var collider in Physics.OverlapSphere(transform.TransformPoint(_hitOffset),_hitRadius,_hitMask,QueryTriggerInteraction.Ignore))
                    {
                        if (collider.transform.IsChildOf(transform)) continue;
                        foreach (var component in collider.GetComponentsInParent<MonoBehaviour>())
                        {
                            if (component is IMeleeDamageable damageable && _hitTargets.Add(damageable))
                                damageable.ReceiveMeleeHit(swing.damage,transform.forward,gameObject);
                        }
                    }
                }
                else
                {
                    if (_slash != null) _slash.gameObject.SetActive(false);
                    if (_swordHitbox != null) _swordHitbox.EndSwing();
                    if (_weaponSocket != null) _weaponSocket.localRotation=_weaponRest;
                }
                if (elapsed >= swing.windup+swing.active+swing.recovery)
                {
                    _swinging=false; _readyAt=Time.time+_attackCooldown;
                }
            }
            if (!_swinging && Time.time >= _readyAt && Time.time-_pressedAt <= _inputBuffer)
            {
                _startedAt=Time.time; _pressedAt=-100f;
                _lunged=false; _swinging=true; _hitTargets.Clear(); SwingStarted?.Invoke();
            }
        }
        public void CancelAttack()
        {
            _swinging=false; _pressedAt=-100f; _readyAt=0f;
            _hitTargets.Clear(); if (_slash != null) _slash.gameObject.SetActive(false);
            if (_swordHitbox != null) _swordHitbox.EndSwing();
            if (_weaponSocket != null) _weaponSocket.localRotation=_weaponRest;
        }
        private void OnDrawGizmosSelected() { Gizmos.color=Color.yellow; Gizmos.DrawWireSphere(transform.TransformPoint(_hitOffset),_hitRadius); }
    }
}
