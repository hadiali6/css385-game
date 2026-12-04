using UnityEngine;

namespace ActionPlatformer
{
    [DefaultExecutionOrder(100)]
    public sealed class PlayerAnimatorBridge : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private PlayerController _motor;
        [SerializeField] private PlayerWeaponBuild _build;
        [SerializeField] private float _runReferenceSpeed = 8f;
        private bool _attacking;
        private float _reactionUntil;
        private int _lastWeapon = -1;
        private int _lastBaseState = -1;
        public Animator Animator => _animator;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private void OnEnable() { _build.Changed += Refresh; }
        private void OnDisable() { _build.Changed -= Refresh; }
        private void Refresh() { _lastWeapon = -1; }
        private void Update()
        {
            if (_build.Current == null) return;
            _animator.SetFloat(Speed, Mathf.Clamp01(_motor.HorizontalVelocity.magnitude / _runReferenceSpeed));
            if (_lastWeapon != _build.Selected)
            {
                _lastWeapon = _build.Selected;
                _lastBaseState = -1;
                _animator.Play("Hold" + _lastWeapon, 1, 0f);
            }
            bool reaction = Time.time < _reactionUntil;
            _animator.SetLayerWeight(1, _attacking || reaction ? 0f : 1f);
            _animator.SetLayerWeight(2, _attacking || reaction ? 1f : 0f);
            int baseState = _motor.IsDashing ? 2 : (_motor.IsGrounded ? 0 : 1);
            if (baseState != _lastBaseState)
            {
                _lastBaseState = baseState;
                _animator.Play(baseState == 0 ? "Locomotion" + _lastWeapon : (baseState == 2 ? "Dashing" : "Airborne"), 0, 0f);
            }
            // Airborne/Dashing states have zero playback speed, not the entire Animator.
            _animator.speed = 1f;
        }
        public void BeginAttack(bool bash)
        {
            _attacking = true; _reactionUntil = 0f;
            _animator.SetLayerWeight(1, 0f); _animator.SetLayerWeight(2, 1f);
            _animator.Play(bash ? "Bash" : "Attack" + _build.Selected, 2, 0f);
        }
        public void AttackTime(bool bash, float normalized)
        {
            _animator.Play(bash ? "Bash" : "Attack" + _build.Selected, 2, Mathf.Clamp01(normalized));
        }
        public void EndAttack() { _attacking = false; }
        public void React()
        {
            _attacking = false; _reactionUntil = Time.time + 0.35f;
            _animator.Play("Hit", 2, 0f);
        }
        public void ResetPose()
        {
            _attacking = false; _reactionUntil = 0f; _lastWeapon = -1;
            _animator.Rebind(); _animator.Update(0f);
        }
    }
}
