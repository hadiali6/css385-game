using UnityEngine;

namespace ActionPlatformer
{
    public sealed class WeaponLoadoutUI : MonoBehaviour
    {
        [SerializeField] private PlayerWeaponBuild _build;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerCombat _combat;
        [SerializeField] private PlayerController _motor;
        [SerializeField] private PlayerHealth _health;
        [SerializeField] private WeaponLoadoutZone[] _zones;
        [SerializeField] private GameObject _panel;
        [SerializeField] private UnityEngine.UI.Button[] _weaponButtons, _perkButtons;
        [SerializeField] private UnityEngine.UI.Button _apply, _cancel;
        [SerializeField] private TMPro.TMP_Text _hud, _prompt, _details, _status;
        [SerializeField] private TMPro.TMP_Text[] _perkLabels;
        private int _weapon, _perk;
        private float _previousScale;
        private CursorLockMode _previousLock;
        private bool _previousVisible, _open, _eligible;
        public bool IsOpen => _open;
        private void OnEnable()
        {
            if(_input==null || _build==null) return;
            _input.InteractPressed+=Open; _input.ClosePressed+=Close; _build.Changed+=RefreshHud;
            for(int i=0;i<_weaponButtons.Length;i++) { int index=i; _weaponButtons[i].onClick.AddListener(()=>ChooseWeapon(index)); }
            for(int i=0;i<_perkButtons.Length;i++) { int index=i; _perkButtons[i].onClick.AddListener(()=>ChoosePerk(index)); }
            _apply.onClick.AddListener(Apply); _cancel.onClick.AddListener(Close);
            _panel.SetActive(false); RefreshHud();
        }
        private void OnDisable()
        {
            Close();
            if(_input==null || _build==null) return;
            _input.InteractPressed-=Open; _input.ClosePressed-=Close; _build.Changed-=RefreshHud;
            foreach(var b in _weaponButtons) b.onClick.RemoveAllListeners();
            foreach(var b in _perkButtons) b.onClick.RemoveAllListeners();
            _apply.onClick.RemoveListener(Apply); _cancel.onClick.RemoveListener(Close);
        }
        private bool CanOpen()
        {
            if(!_health.IsAlive || !_motor.IsGrounded || _motor.IsDashing || _combat.IsSwinging || _input.GameplayBlocked) return false;
            foreach(var z in _zones) if(z!=null && z.Eligible) return true;
            return false;
        }
        private void Update()
        {
            if(_open) return;
            bool eligible=CanOpen();
            if(eligible!=_eligible) { _eligible=eligible; _prompt.text=eligible?"E - Change weapon build":""; }
        }
        public void Open()
        {
            if(_open || !CanOpen()) return;
            _weapon=_build.Selected; _perk=_build.SelectedPerk(_weapon);
            _previousScale=Time.timeScale; _previousLock=Cursor.lockState; _previousVisible=Cursor.visible;
            _open=true; _combat.CancelAttack(); _input.BlockGameplay(true); Time.timeScale=0f;
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true; _panel.SetActive(true); _status.text="";
            RefreshSelection(); _weaponButtons[_weapon].Select();
        }
        public void Close()
        {
            if(!_open) return;
            _open=false; _panel.SetActive(false); Time.timeScale=_previousScale;
            if(_input!=null) _input.BlockGameplay(false);
            Cursor.lockState=_previousLock; Cursor.visible=_previousVisible;
        }
        private void OnApplicationFocus(bool focus) { if(!focus && _open) Close(); }
        public void ChooseWeapon(int index)
        {
            if(!_open) return;
            _weapon=Mathf.Clamp(index,0,_build.Count-1); _perk=_build.SelectedPerk(_weapon); RefreshSelection();
        }
        public void ChoosePerk(int index)
        {
            if(!_open) return;
            _perk=Mathf.Clamp(index,0,_build.Weapon(_weapon).PerkCount-1); RefreshSelection();
        }
        public void Apply()
        {
            if(!_open) return;
            if(!SaveSystem.SaveLoadout(_build.Weapon(_weapon).Id,_build.PerkIds(_weapon,_perk)))
            { _status.text="Save failed. Your previous build is unchanged. Try again or Cancel."; return; }
            _combat.CancelAttack(); _build.Select(_weapon,_perk); Close();
        }
        private void RefreshSelection()
        {
            var w=_build.Weapon(_weapon);var stats=w.Stats(_perk);
            _details.text=$"{w.Label}\n{w.Role}\nDamage {stats.Damage:0.#}   Playback {stats.Playback:0.##}x   Extra recovery {stats.Recovery:0.##}s"+(w.HasShield?$"\nFrontal guard {stats.GuardReduction*100f:0}%   Bash cooldown {stats.BashCooldown:0.##}s":"");
            for(int i=0;i<_weaponButtons.Length;i++) _weaponButtons[i].image.color=i==_weapon?new Color(.34f,.39f,.2f):new Color(.13f,.17f,.21f);
            for(int i=0;i<_perkButtons.Length;i++)
            {
                var p=w.Perk(i); _perkLabels[i].text=(i==_perk?"[Selected] ":"")+p.label+"\n"+p.description;
                _perkButtons[i].image.color=i==_perk?new Color(.34f,.39f,.2f):new Color(.13f,.17f,.21f);
            }
        }
        private void RefreshHud()
        {
            if(_build.Current!=null) _hud.text=_build.Current.Label+" | "+_build.Current.Perk(_build.SelectedPerk(_build.Selected)).label;
        }
    }
}
