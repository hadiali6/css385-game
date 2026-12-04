using System;
using UnityEngine;

namespace ActionPlatformer
{
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private float _maxHP = 100f;
        [SerializeField] private float _killRecovery = 8f;
        [SerializeField] private float _damageInvulnerability = 0.55f;
        [SerializeField] private float _respawnInvulnerability = 1.5f;
        private float _hp, _immuneUntil;
        public CombatTeam Team => CombatTeam.Player;
        public bool IsAlive => _hp > 0f;
        public float HP => _hp;
        public float MaxHP => _maxHP;
        public event Action Died;
        public event Action Changed;
        public event Action HitAccepted;
        private PlayerGuard _guard;
        private PlayerCombat _combat;
        private PlayerAnimatorBridge _presentation;
        private void Awake() { _hp = _maxHP; _guard=GetComponent<PlayerGuard>(); _combat=GetComponent<PlayerCombat>(); _presentation=GetComponent<PlayerAnimatorBridge>(); }
        public void TakeDamage(float damage, Vector3 direction, GameObject source)
        {
            if (!IsAlive || damage <= 0f || Time.time < _immuneUntil) return;
            if (_guard != null) damage = _guard.FilterDamage(damage, source);
            if (_combat != null) _combat.CancelAttack();
            _hp = Mathf.Max(0f, _hp - damage);
            _immuneUntil = Time.time + _damageInvulnerability;
            Changed?.Invoke();
            HitAccepted?.Invoke();
            if (!IsAlive) Died?.Invoke();
            else if (_presentation != null) _presentation.React();
        }
        public void RecoverOnKill() { if (!IsAlive) return; _hp = Mathf.Min(_maxHP, _hp + _killRecovery); Changed?.Invoke(); }
        public void Restore()
        {
            _hp = _maxHP; _immuneUntil = Time.time + _respawnInvulnerability; Changed?.Invoke();
        }
    }
}
