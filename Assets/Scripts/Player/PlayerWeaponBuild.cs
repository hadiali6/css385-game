using System;
using UnityEngine;

namespace ActionPlatformer
{
    public sealed class PlayerWeaponBuild : MonoBehaviour
    {
        [SerializeField] private WeaponDefinition[] _weapons;
        [SerializeField] private Transform _rightSocket, _leftSocket;
        [SerializeField] private GameObject[] _mainVisuals, _shieldVisuals;
        [SerializeField] private Transform[] _contactBases, _contactTips;
        [SerializeField] private Transform _shieldBase, _shieldTip;
        private int _selected;
        private int[] _perks;
        public event Action Changed;
        public int Count => _weapons == null ? 0 : _weapons.Length;
        public int Selected => _selected;
        public WeaponDefinition Current => Count > 0 ? _weapons[_selected] : null;
        public WeaponStats Stats => Current.Stats(SelectedPerk(_selected));
        public Transform ContactBase => _contactBases[_selected];
        public Transform ContactTip => _contactTips[_selected];
        public Transform ShieldBase => _shieldBase;
        public Transform ShieldTip => _shieldTip;
        public WeaponDefinition Weapon(int index) => _weapons[index];
        public int SelectedPerk(int index) => _perks != null && index < _perks.Length ? _perks[index] : 0;
        private void Awake() { _perks = new int[Count]; Select(0, 0); }
        public void Select(int weapon, int perk)
        {
            if (Count == 0) return;
            if (_perks == null || _perks.Length != Count) _perks = new int[Count];
            _selected = Mathf.Clamp(weapon, 0, Count - 1);
            _perks[_selected] = Mathf.Clamp(perk, 0, Current.PerkCount - 1);
            for (int i = 0; i < _mainVisuals.Length; i++) if (_mainVisuals[i] != null) _mainVisuals[i].SetActive(i == _selected);
            for (int i = 0; i < _shieldVisuals.Length; i++) if (_shieldVisuals[i] != null) _shieldVisuals[i].SetActive(i == _selected && Current.HasShield);
            Changed?.Invoke();
        }
        public void Restore(string weaponId, string[] perkIds)
        {
            int selected = 0;
            for (int i = 0; i < Count; i++)
            {
                if (_weapons[i].Id == weaponId) selected = i;
                if (_perks == null) _perks = new int[Count];
                _perks[i] = _weapons[i].PerkIndex(perkIds != null && i < perkIds.Length ? perkIds[i] : null);
            }
            Select(selected, SelectedPerk(selected));
        }
        public string[] PerkIds(int pendingWeapon = -1, int pendingPerk = 0)
        {
            var ids = new string[Count];
            for (int i = 0; i < Count; i++) ids[i] = _weapons[i].Perk(i == pendingWeapon ? pendingPerk : SelectedPerk(i)).id;
            return ids;
        }
    }
}
