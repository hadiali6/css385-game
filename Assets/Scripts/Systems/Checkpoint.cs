using UnityEngine;

namespace ActionPlatformer
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private Transform _respawnPoint;
        private bool _reached;
        private void OnTriggerEnter(Collider other)
        {
            if (_reached || other.GetComponentInParent<PlayerController>() != _session.Player) return;
            _reached = _session.SetCheckpoint(_respawnPoint);
        }
        private void Reset() { GetComponent<BoxCollider>().isTrigger=true; }
    }
}
