using UnityEngine;
using UnityEngine.SceneManagement;

namespace ActionPlatformer
{
    public sealed class LevelSession : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private PlayerCombat _combat;
        [SerializeField] private ThirdPersonCamera _camera;
        [SerializeField] private Transform _spawn;
        [SerializeField] private PlayerHealth _health;
        public event System.Action Respawned;
        [SerializeField] private string _menuScene = "MainMenu";
        [SerializeField] private float _fallbackKillHeight = -20f;
        private Vector3 _checkpointPosition;
        private Quaternion _checkpointRotation;
        private bool _transitioning;
        private static string _requestedScene;
        private static bool _continue;
        public PlayerController Player => _player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRequest() { _requestedScene=null; _continue=false; }
        public static bool LoadLevel(string scene, bool restoreSave)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogError("Scene is not enabled in Build Profiles: "+scene); return false; }
            _requestedScene=scene; _continue=restoreSave;
            SceneManager.LoadScene(scene); return true;
        }
        private void Awake() { if (_health == null) _health = _player.GetComponent<PlayerHealth>(); }
        private void OnEnable() { _input.SavePressed += ManualSave; _input.MenuPressed += ReturnToMenu; if (_health != null) _health.Died += Respawn; }
        private void OnDisable() { _input.SavePressed -= ManualSave; _input.MenuPressed -= ReturnToMenu; if (_health != null) _health.Died -= Respawn; }
        private void Start()
        {
            string scene=gameObject.scene.name;
            _checkpointPosition=_spawn.position; _checkpointRotation=_spawn.rotation;
            bool explicitEntry=_requestedScene == scene;
            bool restore=explicitEntry ? _continue : true;
            _requestedScene=null; _continue=false;
            if (SaveSystem.TryLoad(out var saved))
            {
                var build = _player.GetComponent<PlayerWeaponBuild>();
                if (build != null) build.Restore(saved.weaponId, saved.weaponPerkIds);
                if (restore && saved.lastActiveScene == scene)
                { _checkpointPosition=saved.playerPosition; _checkpointRotation=saved.playerRotation; }
            }
            var safety = GetComponent<LevelSpawnSafety>();
            Physics.SyncTransforms();
            if (safety != null)
            {
                if (!safety.TryResolve(_checkpointPosition, _checkpointRotation, out var safePosition, out var safeRotation))
                {
                    Debug.LogError("No safe spawn exists in the saved progression band. Save preserved; level startup stopped.");
                    _transitioning = true;
                    return;
                }
                if ((_checkpointPosition - safePosition).sqrMagnitude > 0.001f)
                    Debug.LogWarning("Saved pose intersects the revamped dungeon; recovered to a safe anchor in the same progression band.");
                _checkpointPosition = safePosition; _checkpointRotation = safeRotation;
            }
            Respawn();
            // Persist the new level's spawn, but never overwrite a valid Continue pose before applying it.
            SaveSystem.SavePose(scene,_checkpointPosition,_checkpointRotation);
        }
        private void Update() { if (!_transitioning && _player.transform.position.y < _fallbackKillHeight) Respawn(); }
        public bool SetCheckpoint(Transform spawn)
        {
            if (_transitioning) return false;
            _checkpointPosition=spawn.position; _checkpointRotation=spawn.rotation;
            return SaveSystem.SavePose(gameObject.scene.name,_checkpointPosition,_checkpointRotation);
        }
        public void Respawn()
        {
            if (_transitioning) return;
            _input.Clear(); _combat.CancelAttack(); _player.Teleport(_checkpointPosition,_checkpointRotation); _camera.Snap();
            var presentation = _player.GetComponent<PlayerAnimatorBridge>();
            if (presentation != null) presentation.ResetPose();
            if (_health != null) _health.Restore();
            Respawned?.Invoke();
        }
        public void ManualSave()
        {
            if (_transitioning) return;
            SaveSystem.SavePose(gameObject.scene.name,_player.transform.position,_player.transform.rotation);
        }
        public void ReturnToMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(_menuScene)) { Debug.LogError("Menu scene missing from Build Profiles."); return; }
            if (!SaveSystem.SavePose(gameObject.scene.name,_player.transform.position,_player.transform.rotation)) return;
            _transitioning=true; LoadLevel(_menuScene,false);
        }
        public void Complete(string nextScene)
        {
            if (_transitioning) return;
            if (!Application.CanStreamedLevelBeLoaded(nextScene)) { Debug.LogError("Next scene missing from Build Profiles: "+nextScene); return; }
            // Save the safe checkpoint rather than the goal trigger, avoiding a Continue/goal loop.
            if (!SaveSystem.SavePose(gameObject.scene.name,_checkpointPosition,_checkpointRotation,gameObject.scene.name)) return;
            _transitioning=true; LoadLevel(nextScene,false);
        }
    }
}
