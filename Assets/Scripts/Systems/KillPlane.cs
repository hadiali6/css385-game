using UnityEngine;

namespace ActionPlatformer
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class KillPlane : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == _session.Player) _session.Respawn();
        }
        private void Reset() { GetComponent<BoxCollider>().isTrigger=true; }
    }
}
