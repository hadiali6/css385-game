using UnityEngine;

namespace ActionPlatformer
{
    [DefaultExecutionOrder(-100)]
    public sealed class SkeletonAnimatorBridge : MonoBehaviour
    {
        [Header("Existing Gameplay")]
        [SerializeField] private Animator _animator;
        [SerializeField] private PlayerController _player;
        [SerializeField] private PlayerCombat _combat;
        [SerializeField] private EnemyController _enemy;
        [SerializeField] private UnityEngine.AI.NavMeshAgent _agent;
        [Header("Rig")]
        [SerializeField] private Transform _owner, _grip;
        [SerializeField] private Transform _hips;
        [SerializeField] private Vector3 _hipsRestPosition;
        [SerializeField] private Transform _leftArm, _leftForearm, _leftHand;
        [SerializeField] private Transform _rightArm, _rightForearm, _rightHand;
        [SerializeField] private Transform _leftThigh, _rightThigh, _leftShin, _rightShin;
        [Header("Procedural Presentation")]
        [SerializeField] private float _strideRate = 8f;
        [SerializeField] private float _strideAngle = 24f;
        [SerializeField] private float _visualSwingDuration = 0.44f;
        [SerializeField] private Vector3 _leftRest = new Vector3(-0.38f, 1.05f, 0.25f);
        [SerializeField] private Vector3 _rightRest = new Vector3(0.4f, 1.1f, 0.4f);
        [SerializeField] private Vector3 _rightRaised = new Vector3(0.6f, 1.45f, 0.3f);
        [SerializeField] private Vector3 _rightStrike = new Vector3(-0.25f, 1.15f, 0.75f);
        private Quaternion _leftThighRest, _rightThighRest, _leftShinRest, _rightShinRest;
        private float _swingAt = -100f, _stridePhase;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int State = Animator.StringToHash("State");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly int Dashing = Animator.StringToHash("Dashing");
        private static readonly int Attack = Animator.StringToHash("Attack");

        private void Awake()
        {
            _leftThighRest = _leftThigh.localRotation; _rightThighRest = _rightThigh.localRotation;
            _leftShinRest = _leftShin.localRotation; _rightShinRest = _rightShin.localRotation;
        }
        private void OnEnable()
        {
            _swingAt = -100f; _stridePhase = 0f;
            if (_combat != null) _combat.SwingStarted += OnSwing;
        }
        private void OnDisable() { if (_combat != null) _combat.SwingStarted -= OnSwing; }
        private void OnSwing() { _swingAt = Time.time; _animator.SetTrigger(Attack); }
        private void Update()
        {
            float speed = MotionSpeed();
            _stridePhase += Time.deltaTime * _strideRate * Mathf.Clamp(speed / 4f, 0f, 2f);
            _animator.SetFloat(Speed, speed);
            _animator.SetInteger(State, _enemy != null ? (int)_enemy.State : (_combat != null && _combat.IsActive ? (int)EnemyState.Attack : (speed > 0.1f ? (int)EnemyState.Chase : (int)EnemyState.Idle)));
            _animator.SetBool(Grounded, _player == null || _player.IsGrounded);
            _animator.SetBool(Dashing, _player != null && _player.IsDashing);
        }
        private float MotionSpeed()
        {
            if (_player != null) return _player.HorizontalVelocity.magnitude;
            return _agent != null && _agent.enabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0f;
        }
        private void LateUpdate()
        {
            if (_enemy != null && _enemy.State == EnemyState.Dead) return;
            // Empty humanoid states reset the hips around the Avatar origin.
            // Presentation owns this translation; gameplay owns the character root.
            if (_hips != null) _hips.localPosition = _hipsRestPosition;
            _leftThigh.localRotation = _leftThighRest; _rightThigh.localRotation = _rightThighRest;
            _leftShin.localRotation = _leftShinRest; _rightShin.localRotation = _rightShinRest;
            float strength = Mathf.Clamp01(MotionSpeed() / 3.5f);
            if (_player != null && !_player.IsGrounded) strength = 0f;
            float stride = Mathf.Sin(_stridePhase) * _strideAngle * strength;
            _leftThigh.rotation = Quaternion.AngleAxis(stride, _owner.right) * _leftThigh.rotation;
            _rightThigh.rotation = Quaternion.AngleAxis(-stride, _owner.right) * _rightThigh.rotation;
            _leftShin.rotation = Quaternion.AngleAxis(Mathf.Max(0f, -stride), _owner.right) * _leftShin.rotation;
            _rightShin.rotation = Quaternion.AngleAxis(Mathf.Max(0f, stride), _owner.right) * _rightShin.rotation;
            Vector3 rightTarget = _rightRest;
            if (_enemy != null)
            {
                if (_enemy.State == EnemyState.Windup) rightTarget = Vector3.Lerp(_rightRest, _rightRaised, Mathf.Clamp01(_enemy.StateAge / _enemy.WindupDuration));
                else if (_enemy.State == EnemyState.Attack) rightTarget = Vector3.Lerp(_rightRaised, _rightStrike, Mathf.Clamp01(_enemy.StateAge / _enemy.AttackDuration));
                else if (_enemy.State == EnemyState.Cooldown) rightTarget = Vector3.Lerp(_rightStrike, _rightRest, Mathf.Clamp01(_enemy.StateAge / _enemy.CooldownDuration));
                else if (_enemy.State == EnemyState.Stagger) rightTarget = _rightRest - Vector3.forward * 0.2f;
            }
            else
            {
                float phase = (Time.time - _swingAt) / _visualSwingDuration;
                if (phase >= 0f && phase <= 1f)
                    rightTarget = phase < 0.3f ? Vector3.Lerp(_rightRest, _rightRaised, phase / 0.3f)
                        : phase < 0.6f ? Vector3.Lerp(_rightRaised, _rightStrike, (phase - 0.3f) / 0.3f)
                        : Vector3.Lerp(_rightStrike, _rightRest, (phase - 0.6f) / 0.4f);
            }
            PoseArm(_leftArm, _leftForearm, _leftHand, _leftRest, -1f);
            PoseArm(_rightArm, _rightForearm, _rightHand, rightTarget, 1f);
            // Keep the grip facing forward; the existing combat script still rotates its child WeaponSocket.
            _grip.rotation = _owner.rotation;
        }
        private void PoseArm(Transform upper, Transform lower, Transform hand, Vector3 localTarget, float side)
        {
            Vector3 start = upper.position;
            Vector3 target = _owner.TransformPoint(localTarget);
            float upperLength = Vector3.Distance(start, lower.position), lowerLength = Vector3.Distance(lower.position, hand.position);
            Vector3 direction = target - start;
            float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);
            direction.Normalize(); target = start + direction * distance;
            float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
            float bend = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 pole = Vector3.ProjectOnPlane(_owner.right * side - _owner.forward, direction).normalized;
            Vector3 elbow = start + direction * along + pole * bend;
            upper.rotation = Quaternion.FromToRotation(lower.position - start, elbow - start) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
        }
    }
}
