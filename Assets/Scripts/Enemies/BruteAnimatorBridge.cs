using UnityEngine;

namespace ActionPlatformer
{
    [DefaultExecutionOrder(-100)]
    public sealed class BruteAnimatorBridge : MonoBehaviour
    {
        [Header("Existing Brute Components")]
        [SerializeField] private EnemyController _enemy;
        [SerializeField] private Animator _animator;
        [SerializeField] private UnityEngine.AI.NavMeshAgent _agent;
        [Header("Grounded Rig Pose")]
        [SerializeField] private Transform _hips;
        [SerializeField] private Vector3 _hipsRestPosition;
        [SerializeField] private Transform[] _legBones;
        [SerializeField] private Quaternion[] _legRestRotations;
        [Header("Unarmed Slam")]
        [SerializeField] private Transform _leftArm, _leftForearm, _leftHand;
        [SerializeField] private Transform _rightArm, _rightForearm, _rightHand;
        [SerializeField] private Vector3 _restHand = new Vector3(0.65f, 1.25f, 0.45f);
        [SerializeField] private Vector3 _raisedHand = new Vector3(0.65f, 2.9f, 0.65f);
        [SerializeField] private Vector3 _slamHand = new Vector3(0.45f, 1.1f, 1.65f);
        private static readonly int StateParameter = Animator.StringToHash("State");
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");

        private void OnEnable()
        {
            if (_animator == null) return;
            _animator.Rebind();
            _animator.SetInteger(StateParameter, (int)EnemyState.Idle);
            _animator.SetFloat(SpeedParameter, 0f);
        }
        private void LateUpdate()
        {
            if (_enemy == null || _animator == null) return;
            if (_enemy.State != EnemyState.Dead)
            {
                // These states have no leg clips; keep the authored standing pose
                // instead of the humanoid Avatar's zero-origin fallback pose.
                if (_hips != null) _hips.localPosition = _hipsRestPosition;
                if (_legBones != null && _legRestRotations != null)
                    for (int i = 0; i < Mathf.Min(_legBones.Length, _legRestRotations.Length); i++)
                        if (_legBones[i] != null) _legBones[i].localRotation = _legRestRotations[i];
            }
            _animator.SetInteger(StateParameter, (int)_enemy.State);
            bool moving = _enemy.State == EnemyState.Chase || _enemy.State == EnemyState.Patrol;
            float speed = moving && _agent != null && _agent.enabled && _agent.isOnNavMesh ? _agent.velocity.magnitude : 0f;
            _animator.SetFloat(SpeedParameter, speed);
            Vector3 hand = _restHand;
            switch (_enemy.State)
            {
                case EnemyState.Windup:
                    hand = Vector3.Lerp(_restHand, _raisedHand, Mathf.SmoothStep(0f, 1f, _enemy.StateAge / _enemy.WindupDuration)); break;
                case EnemyState.Attack:
                    hand = Vector3.Lerp(_raisedHand, _slamHand, Mathf.SmoothStep(0f, 1f, _enemy.StateAge / _enemy.AttackDuration)); break;
                case EnemyState.Cooldown:
                    hand = Vector3.Lerp(_slamHand, _restHand, Mathf.SmoothStep(0f, 1f, _enemy.StateAge / _enemy.CooldownDuration)); break;
                case EnemyState.Dead: return;
            }
            PoseArm(_leftArm, _leftForearm, _leftHand, hand, 1f);
            PoseArm(_rightArm, _rightForearm, _rightHand, hand, -1f);
        }
        private void PoseArm(Transform upper, Transform lower, Transform hand, Vector3 localTarget, float side)
        {
            if (upper == null || lower == null || hand == null) return;
            localTarget.x *= side;
            Vector3 target = _enemy.transform.TransformPoint(localTarget);
            Vector3 start = upper.position;
            float upperLength = Vector3.Distance(start, lower.position);
            float lowerLength = Vector3.Distance(lower.position, hand.position);
            Vector3 direction = target - start;
            float distance = Mathf.Clamp(direction.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);
            direction.Normalize(); target = start + direction * distance;
            float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
            float bend = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            Vector3 pole = Vector3.ProjectOnPlane(_enemy.transform.right * side - _enemy.transform.forward, direction).normalized;
            Vector3 elbow = start + direction * along + pole * bend;
            upper.rotation = Quaternion.FromToRotation(lower.position - start, elbow - start) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
        }
    }
}
