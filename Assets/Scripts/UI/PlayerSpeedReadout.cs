using UnityEngine;

namespace ActionPlatformer
{
    public sealed class PlayerSpeedReadout : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private PlayerCombat _combat;
        [SerializeField] private TMPro.TMP_Text _label;
        [SerializeField] private float _refreshInterval = 0.08f;
        private float _nextRefresh;
        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh=Time.unscaledTime+_refreshInterval;
            _label.SetText("Horizontal speed: {0:1} m/s    |    Combo: {1:0}",_player.HorizontalSpeed,_combat.ComboStep);
        }
    }
}
