using UnityEngine;

namespace ActionPlatformer
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class GoalZone : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private string _nextScene = "MainMenu";
        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == _session.Player) _session.Complete(_nextScene);
        }
        private void Reset() { GetComponent<BoxCollider>().isTrigger=true; }
    }
}
