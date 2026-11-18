using UnityEngine;

namespace ActionPlatformer
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputReader))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private Transform _camera;
        [Header("Ground Movement")]
        [SerializeField] private float _walkSpeed = 8f;
        [SerializeField] private float _groundAcceleration = 45f;
        [SerializeField] private float _groundFriction = 30f;
        [SerializeField] private float _rotationSharpness = 18f;
        [Header("Jump / Air")]
        [SerializeField] private float _gravity = -28f;
        [SerializeField] private float _jumpHeight = 2.2f;
        [SerializeField] private float _airAcceleration = 18f;
        [SerializeField] private float _airWishSpeed = 8f;
        [SerializeField] private float _terminalVelocity = -50f;
        [SerializeField] private float _jumpBuffer = 0.15f;
        [SerializeField] private float _coyoteTime = 0.1f;
        [SerializeField] private LayerMask _groundMask = 1;
        [Header("Bunny Hop")]
        [SerializeField] private float _landingGrace = 0.12f;
        [SerializeField] private float _hopMultiplier = 1.06f;
        [SerializeField] private float _speedCap = 20f;
        private CharacterController _controller;
        private PlayerInputReader _input;
        private Vector3 _horizontal;
        private float _vertical, _lastGrounded = -100f, _landedAt = -100f, _jumpAt = -100f;
        private int _jumps;
        private bool _grounded, _suppressGround;
        public float HorizontalSpeed => _horizontal.magnitude;
        public Vector3 HorizontalVelocity => _horizontal;
        public bool IsGrounded => _grounded;

        private void Awake() { _controller = GetComponent<CharacterController>(); _input = GetComponent<PlayerInputReader>(); }
        private void OnEnable() { _input.JumpPressed += QueueJump; }
        private void OnDisable() { _input.JumpPressed -= QueueJump; }
        private void QueueJump() { _jumpAt = Time.time; }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool touching = _controller.isGrounded && _vertical <= 0f && !_suppressGround;
            _suppressGround = false;
            bool landed = touching && !_grounded;
            _grounded = touching;
            if (landed) { _jumps = 0; _landedAt = Time.time; }
            if (_grounded) { _lastGrounded = Time.time; _vertical = -2f; }
            Vector2 axis = Cursor.lockState == CursorLockMode.Locked ? _input.Move : Vector2.zero;
            Vector3 forward = _camera != null ? _camera.forward : Vector3.forward;
            forward.y = 0f; forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 wish = Vector3.ClampMagnitude(forward * axis.y + right * axis.x, 1f);
            bool grace = _grounded && Time.time - _landedAt <= _landingGrace;
            // Preserve the landing velocity until the grace window expires; do not clamp it to walking speed.
            if (_grounded && !grace)
                _horizontal = Vector3.MoveTowards(_horizontal, wish * _walkSpeed,
                    (wish.sqrMagnitude > 0f ? _groundAcceleration : _groundFriction) * dt);
            else if (wish.sqrMagnitude > 0f)
            {
                Vector3 direction = wish.normalized;
                float available = _airWishSpeed * wish.magnitude - Vector3.Dot(_horizontal, direction);
                if (available > 0f) _horizontal += direction * Mathf.Min(available, _airAcceleration * dt);
            }
            _horizontal = Vector3.ClampMagnitude(_horizontal, _speedCap);
            if (Time.time - _jumpAt <= _jumpBuffer)
            {
                bool groundJump = _grounded || (_jumps == 0 && Time.time - _lastGrounded <= _coyoteTime);
                // Near a landing, keep the press buffered instead of spending the double jump.
                bool aboutToLand = !_grounded && _vertical < 0f && Physics.SphereCast(
                    transform.position + _controller.center - Vector3.up * (_controller.height * 0.5f - _controller.radius),
                    _controller.radius * 0.85f, Vector3.down, out _, Mathf.Abs(_vertical) * _jumpBuffer + 0.12f, _groundMask, QueryTriggerInteraction.Ignore);
                if (groundJump || (_jumps < 2 && !aboutToLand))
                {
                    if (groundJump && grace && HorizontalSpeed > _walkSpeed * 0.5f)
                        _horizontal = Vector3.ClampMagnitude(_horizontal * _hopMultiplier, _speedCap);
                    _vertical = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                    _jumps = groundJump ? 1 : 2;
                    _grounded = false; _suppressGround = true; _jumpAt = -100f; _lastGrounded = -100f;
                }
            }
            _vertical = Mathf.Max(_vertical + _gravity * dt, _terminalVelocity);
            CollisionFlags flags = _controller.Move((_horizontal + Vector3.up * _vertical) * dt);
            if ((flags & CollisionFlags.Above) != 0 && _vertical > 0f) _vertical = 0f;
            if (wish.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(wish), 1f - Mathf.Exp(-_rotationSharpness * dt));
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.normal.y < 0.3f)
            {
                Vector3 normal = hit.normal; normal.y = 0f; normal.Normalize();
                float into = Vector3.Dot(_horizontal, normal);
                if (into < 0f) _horizontal -= normal * into;
            }
        }

        public void AddHorizontalImpulse(Vector3 impulse)
        {
            impulse.y = 0f;
            _horizontal = Vector3.ClampMagnitude(_horizontal + impulse, _speedCap);
        }
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _horizontal = Vector3.zero; _vertical = 0f; _jumps = 0;
            _grounded = false; _suppressGround = false;
            _lastGrounded = _landedAt = _jumpAt = -100f;
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position + Vector3.up, transform.position + Vector3.up + _horizontal * 0.25f);
        }
    }
}
