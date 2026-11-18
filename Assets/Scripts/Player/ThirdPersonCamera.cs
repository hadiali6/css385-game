using UnityEngine;

namespace ActionPlatformer
{
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private Vector3 _pivotOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private float _distance = 5f;
        [SerializeField] private float _mouseSensitivity = 0.12f;
        [SerializeField] private float _orbitSharpness = 22f;
        [SerializeField] private float _returnSharpness = 8f;
        [SerializeField] private float _minPitch = -25f;
        [SerializeField] private float _maxPitch = 70f;
        [SerializeField] private float _collisionRadius = 0.25f;
        [SerializeField] private float _wallPadding = 0.08f;
        [SerializeField] private LayerMask _collisionMask = 1;
        private float _yaw, _pitch = 15f, _currentDistance;
        private Quaternion _orbit;

        private void Start() { Snap(); }
        public void Snap()
        {
            if (_target == null) return;
            _yaw = _target.eulerAngles.y; _pitch = 15f;
            _orbit = Quaternion.Euler(_pitch, _yaw, 0f); _currentDistance = _distance;
            PlaceCamera(0f);
        }
        private void LateUpdate()
        {
            if (_target == null || _input == null) return;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                // Mouse delta is already per-frame displacement: do not multiply it by deltaTime.
                _yaw += _input.Look.x * _mouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - _input.Look.y * _mouseSensitivity, _minPitch, _maxPitch);
            }
            _orbit = Quaternion.Slerp(_orbit, Quaternion.Euler(_pitch, _yaw, 0f), 1f - Mathf.Exp(-_orbitSharpness * Time.deltaTime));
            PlaceCamera(Time.deltaTime);
        }
        private void PlaceCamera(float dt)
        {
            Vector3 pivot = _target.position + _pivotOffset;
            Vector3 backwards = _orbit * Vector3.back;
            float safeDistance = _distance;
            if (Physics.SphereCast(pivot, _collisionRadius, backwards, out var hit, _distance, _collisionMask, QueryTriggerInteraction.Ignore))
                safeDistance = Mathf.Max(0f, hit.distance - _wallPadding);
            // Snap inward immediately; ease outward only, so smoothing cannot drag the camera through a wall.
            _currentDistance = safeDistance < _currentDistance || dt == 0f ? safeDistance :
                Mathf.Lerp(_currentDistance, safeDistance, 1f - Mathf.Exp(-_returnSharpness * dt));
            transform.SetPositionAndRotation(pivot + backwards * _currentDistance, _orbit);
        }
    }
}
