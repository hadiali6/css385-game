using UnityEngine;

namespace ActionPlatformer
{
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerGuard : MonoBehaviour
    {
        [SerializeField] private PlayerCombat _combat;
        [SerializeField] private PlayerWeaponBuild _build;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private float _frontalAngle = 120f;
        public bool Guarding => _combat.Guarding && _combat.CanDefend && !_input.GameplayBlocked;
        private void OnEnable() { _input.BashPressed += Bash; }
        private void OnDisable() { _input.BashPressed -= Bash; _combat.SetGuarding(false); }
        private void Update() { _combat.SetGuarding(_input.GuardHeld && !_input.GameplayBlocked); }
        private void Bash() { _combat.TryAttack(true); }
        public float FilterDamage(float damage, GameObject source)
        {
            if(!Guarding || source==null || source.GetComponentInParent<EnemyController>()==null) return damage;
            Vector3 incoming=source.transform.position-transform.position; incoming.y=0f;
            if(incoming.sqrMagnitude < 0.001f || Vector3.Angle(transform.forward,incoming)>_frontalAngle*.5f) return damage;
            return damage*(1f-_build.Stats.GuardReduction);
        }
    }
}
