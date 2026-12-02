using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ActionPlatformer
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public event Action JumpPressed;
        public event Action DashPressed;
        public event Action AttackPressed;
        public event Action SavePressed;
        public event Action MenuPressed;
        private UnityEngine.InputSystem.InputActionMap _map;
        private UnityEngine.InputSystem.InputAction _move, _look;

        private void Awake()
        {
            _map = new UnityEngine.InputSystem.InputActionMap("Gameplay");
            _move = _map.AddAction("Move", UnityEngine.InputSystem.InputActionType.Value);
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.performed += c => Move = c.ReadValue<Vector2>();
            _move.canceled += c => Move = Vector2.zero;
            _look = _map.AddAction("Look", UnityEngine.InputSystem.InputActionType.Value, "<Mouse>/delta");
            _look.performed += c => Look = c.ReadValue<Vector2>();
            _look.canceled += c => Look = Vector2.zero;
            _map.AddAction("Jump", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/space").performed += c => { if (Cursor.lockState == CursorLockMode.Locked) JumpPressed?.Invoke(); };
            _map.AddAction("Attack", UnityEngine.InputSystem.InputActionType.Button, "<Mouse>/leftButton").performed += c =>
            {
                if (Cursor.lockState != CursorLockMode.Locked) { LockCursor(); return; }
                AttackPressed?.Invoke();
            };
            _map.AddAction("Dash", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/leftShift").performed += c => { if (Cursor.lockState == CursorLockMode.Locked) DashPressed?.Invoke(); };
            _map.AddAction("Save", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/f5").performed += c => SavePressed?.Invoke();
            _map.AddAction("Menu", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/tab").performed += c => MenuPressed?.Invoke();
            _map.AddAction("Unlock", UnityEngine.InputSystem.InputActionType.Button, "<Keyboard>/escape").performed += c => { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; };
        }
        private void OnEnable() { _map.Enable(); LockCursor(); }
        private void OnDisable() { _map.Disable(); Move = Look = Vector2.zero; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        private void OnDestroy() { _map.Dispose(); }
        private void OnApplicationFocus(bool focused) { if (!focused) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }
        private static void LockCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
    }
}
