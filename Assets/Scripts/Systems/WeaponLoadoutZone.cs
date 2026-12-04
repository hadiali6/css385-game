using UnityEngine;

namespace ActionPlatformer
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WeaponLoadoutZone : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private EncounterRoom _room;
        private BoxCollider _volume;
        private void Awake() { _volume=GetComponent<BoxCollider>(); }
        public bool ContainsPlayer => _volume!=null && _player!=null && _volume.bounds.Contains(_player.transform.position+Vector3.up);
        public bool Eligible => isActiveAndEnabled && ContainsPlayer && (_room==null || _room.EnemiesRemaining==0 || _room.IsCleared);
        private void OnDrawGizmosSelected()
        {
            var box=GetComponent<BoxCollider>(); Gizmos.color=Color.cyan; Gizmos.matrix=transform.localToWorldMatrix; Gizmos.DrawWireCube(box.center,box.size);
        }
    }
}
