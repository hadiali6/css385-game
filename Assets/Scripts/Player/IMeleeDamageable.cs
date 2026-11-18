using UnityEngine;

namespace ActionPlatformer
{
    public interface IMeleeDamageable
    {
        void ReceiveMeleeHit(float damage, Vector3 direction, GameObject source);
    }
}
