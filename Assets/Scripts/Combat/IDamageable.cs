using UnityEngine;

namespace ActionPlatformer
{
    public enum CombatTeam { Player, Enemy }
    public interface IDamageable
    {
        CombatTeam Team { get; }
        bool IsAlive { get; }
        void TakeDamage(float damage, Vector3 direction, GameObject source);
    }
}
