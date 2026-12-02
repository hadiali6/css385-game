using UnityEngine;

namespace ActionPlatformer
{
    public sealed class PlayerHPReadout : MonoBehaviour
    {
        [SerializeField] private PlayerHealth _health;
        [SerializeField] private TMPro.TMP_Text _label;
        private void OnEnable() { _health.Changed += Refresh; Refresh(); }
        private void Start() { Refresh(); }
        private void OnDisable() { _health.Changed -= Refresh; }
        private void Refresh() { _label.SetText("HP: {0:0} / {1:0}",_health.HP,_health.MaxHP); }
    }
}
