using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ActionPlatformer
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool GameplayBlocked { get; private set; }
        public bool GuardHeld { get; private set; }
        public event Action JumpPressed, DashPressed, AttackPressed, SavePressed, MenuPressed, BashPressed, InteractPressed, ClosePressed, Cleared;
        private UnityEngine.InputSystem.InputActionMap _map;
        private UnityEngine.InputSystem.InputAction _move, _look;
        private bool CanPlay => !GameplayBlocked && Cursor.lockState == CursorLockMode.Locked;
        private void Awake()
        {
            _map = new UnityEngine.InputSystem.InputActionMap("Gameplay");
            _move = _map.AddAction("Move", UnityEngine.InputSystem.InputActionType.Value);
            _move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            _move.performed += c => { if(CanPlay) Move=c.ReadValue<Vector2>(); };
            _move.canceled += c => Move=Vector2.zero;
            _look = _map.AddAction("Look",UnityEngine.InputSystem.InputActionType.Value,"<Mouse>/delta");
            _look.performed += c => { if(CanPlay) Look=c.ReadValue<Vector2>(); };
            _look.canceled += c => Look=Vector2.zero;
            Button("Jump","<Keyboard>/space").performed += c => { if(CanPlay) JumpPressed?.Invoke(); };
            Button("Dash","<Keyboard>/leftShift").performed += c => { if(CanPlay) DashPressed?.Invoke(); };
            Button("Attack","<Mouse>/leftButton").performed += c =>
            {
                if(GameplayBlocked) return;
                if(Cursor.lockState!=CursorLockMode.Locked) { LockCursor(); return; }
                AttackPressed?.Invoke();
            };
            var guard=Button("Guard","<Mouse>/rightButton");
            guard.performed += c => { if(CanPlay) GuardHeld=true; };
            guard.canceled += c => GuardHeld=false;
            Button("Bash","<Keyboard>/q").performed += c => { if(CanPlay) BashPressed?.Invoke(); };
            Button("Loadout","<Keyboard>/e").performed += c => { if(CanPlay) InteractPressed?.Invoke(); };
            Button("Save","<Keyboard>/f5").performed += c => { if(!GameplayBlocked) SavePressed?.Invoke(); };
            Button("Menu","<Keyboard>/tab").performed += c => { if(GameplayBlocked) ClosePressed?.Invoke(); else MenuPressed?.Invoke(); };
            Button("Unlock","<Keyboard>/escape").performed += c =>
            {
                if(GameplayBlocked) { ClosePressed?.Invoke(); return; }
                Clear(); Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            };
        }
        private UnityEngine.InputSystem.InputAction Button(string name,string binding) => _map.AddAction(name,UnityEngine.InputSystem.InputActionType.Button,binding);
        public void BlockGameplay(bool blocked)
        {
            GameplayBlocked=blocked; Clear();
        }
        public void Clear() { Move=Look=Vector2.zero; GuardHeld=false; Cleared?.Invoke(); }
        private void OnEnable() { _map.Enable(); LockCursor(); }
        private void OnDisable() { _map.Disable(); GameplayBlocked=false; Clear(); Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
        private void OnDestroy() { _map.Dispose(); }
        private void OnApplicationFocus(bool focused) { if(!focused) { Clear(); Cursor.lockState=CursorLockMode.None; Cursor.visible=true; } }
        private static void LockCursor() { Cursor.lockState=CursorLockMode.Locked; Cursor.visible=false; }
    }
}
