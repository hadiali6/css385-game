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
        private void Awake() { _hp = _maxHP; }
        public void TakeDamage(float damage, Vector3 direction, GameObject source)
        {
            if (!IsAlive || damage <= 0f || Time.time < _immuneUntil) return;
            _hp = Mathf.Max(0f, _hp - damage);
            _immuneUntil = Time.time + _damageInvulnerability;
            Changed?.Invoke();
            if (!IsAlive) Died?.Invoke();
        }
        public void RecoverOnKill() { if (!IsAlive) return; _hp = Mathf.Min(_maxHP, _hp + _killRecovery); Changed?.Invoke(); }
        public void Restore()
        {
            _hp = _maxHP; _immuneUntil = Time.time + _respawnInvulnerability; Changed?.Invoke();
        }
    }
}
