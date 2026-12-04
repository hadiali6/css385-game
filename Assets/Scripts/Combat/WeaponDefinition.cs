using System;
using UnityEngine;

namespace ActionPlatformer
{
    public enum WeaponClass { SwordShield, Greatsword, Warhammer, Polearm }

    [Serializable]
    public struct WeaponPerk
    {
        public string id, label, description;
        public float damage, playback, recovery, radius, lunge, knockback, bashCooldown, bashKnockback, extraReach, guardReduction;
    }

    public struct WeaponStats
    {
        public float Damage, Playback, Recovery, Radius, Lunge, Knockback, BashCooldown, BashKnockback, ExtraReach, GuardReduction;
    }

    [CreateAssetMenu(menuName = "Action Platformer/Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [SerializeField] private string _id, _label, _role;
        [SerializeField] private WeaponClass _class;
        [SerializeField] private GameObject _visual, _shieldVisual;
        [SerializeField] private AnimationClip _attack, _idle, _hold, _bash;
        [Header("Timing and contact")]
        [SerializeField] private Vector2 _contactWindow = new Vector2(0.28f, 0.45f);
        [SerializeField] private Vector2 _bashWindow = new Vector2(0.12f, 0.28f);
        [SerializeField] private float _damage = 20f, _playback = 1f, _recovery = 0.15f, _radius = 0.14f, _lunge = 1f, _knockback = 1f;
        [SerializeField] private float _bashDamage = 12f, _bashCooldown = 1.5f, _bashKnockback = 1.6f;
        [SerializeField] private float _arc = 160f;
        [SerializeField] private WeaponPerk[] _perks;
        public string Id => _id;
        public string Label => _label;
        public string Role => _role;
        public WeaponClass Class => _class;
        public bool HasShield => _class == WeaponClass.SwordShield;
        public GameObject Visual => _visual;
        public GameObject ShieldVisual => _shieldVisual;
        public AnimationClip Attack => _attack;
        public AnimationClip Idle => _idle;
        public AnimationClip Hold => _hold;
        public AnimationClip Bash => _bash;
        public Vector2 ContactWindow => _contactWindow;
        public Vector2 BashWindow => _bashWindow;
        public float BashDamage => _bashDamage;
        public float Arc => _arc;
        public int PerkCount => _perks == null ? 0 : _perks.Length;
        public WeaponPerk Perk(int index) => _perks[Mathf.Clamp(index, 0, _perks.Length - 1)];
        public int PerkIndex(string id)
        {
            for (int i = 0; i < PerkCount; i++) if (_perks[i].id == id) return i;
            return 0;
        }
        public WeaponStats Stats(int perk)
        {
            var p = Perk(perk);
            return new WeaponStats {
                Damage = _damage * Mathf.Max(0.1f, p.damage), Playback = _playback * Mathf.Clamp(p.playback, 0.5f, 2f),
                Recovery = _recovery * Mathf.Max(0.1f, p.recovery), Radius = Mathf.Clamp(_radius * p.radius, 0.04f, 0.35f),
                Lunge = _lunge * Mathf.Max(0f, p.lunge), Knockback = _knockback * Mathf.Max(0f, p.knockback),
                BashCooldown = _bashCooldown * Mathf.Max(0.1f, p.bashCooldown), BashKnockback = _bashKnockback * Mathf.Max(0f, p.bashKnockback),
                ExtraReach = Mathf.Clamp(p.extraReach, 0f, 0.2f), GuardReduction = Mathf.Clamp(p.guardReduction <= 0f ? 0.5f : p.guardReduction, 0f, 0.85f)
            };
        }
    }
}
