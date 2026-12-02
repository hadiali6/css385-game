using UnityEngine;

namespace ActionPlatformer
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class EncounterRoom : MonoBehaviour
    {
        [SerializeField] private LevelSession _session;
        [SerializeField] private PlayerHealth _playerHealth;
        [SerializeField] private EnemyController[] _enemies;
        [SerializeField] private GameObject _exitGate;
        [SerializeField] private float _exitZ;
        private Vector3[] _positions;
        private Quaternion[] _rotations;
        private BoxCollider _trigger;
        private int _remaining;
        private bool _active, _cleared, _initialized;
        public bool IsCleared => _cleared;
        public int EnemiesRemaining => _remaining;
        private void Awake()
        {
            _trigger=GetComponent<BoxCollider>();
            _positions=new Vector3[_enemies.Length]; _rotations=new Quaternion[_enemies.Length];
            for(int i=0;i<_enemies.Length;i++) { _positions[i]=_enemies[i].transform.position; _rotations[i]=_enemies[i].transform.rotation; }
            _exitGate.SetActive(true);
        }
        private void OnEnable()
        {
            _session.Respawned += OnRespawn;
            foreach(var enemy in _enemies) enemy.Died += OnEnemyDied;
        }
        private void OnDisable()
        {
            _session.Respawned -= OnRespawn;
            foreach(var enemy in _enemies) enemy.Died -= OnEnemyDied;
        }
        private void OnRespawn()
        {
            // Infer already-traversed rooms from a saved checkpoint pose without changing GameData.
            if(!_initialized)
            {
                _initialized=true;
                if(_session.Player.transform.position.z>_exitZ) { _cleared=true; _exitGate.SetActive(false); }
            }
            if(_cleared) return;
            _active=false; _remaining=0;
            for(int i=0;i<_enemies.Length;i++)
            {
                if(_enemies[i].gameObject.activeSelf) _enemies[i].ResetEnemy(_positions[i],_rotations[i]);
                _enemies[i].gameObject.SetActive(false);
            }
            _exitGate.SetActive(true);
            if(_trigger.bounds.Contains(_session.Player.transform.position+Vector3.up)) BeginEncounter();
        }
        private void OnTriggerEnter(Collider other)
        {
            if(other.GetComponentInParent<PlayerController>()==_session.Player) BeginEncounter();
        }
        private void BeginEncounter()
        {
            if(_active || _cleared) return;
            _active=true; _remaining=_enemies.Length;
            _exitGate.SetActive(true);
            for(int i=0;i<_enemies.Length;i++)
            {
                var enemy=_enemies[i]; enemy.gameObject.SetActive(true);
                enemy.ResetEnemy(_positions[i],_rotations[i]); enemy.Engage(_playerHealth,_trigger.bounds);
            }
            if(_remaining==0) Clear();
        }
        private void OnEnemyDied(EnemyController enemy)
        {
            if(!_active || _cleared) return;
            _remaining=Mathf.Max(0,_remaining-1);
            if(_remaining==0) Clear();
        }
        private void Clear() { _cleared=true; _active=false; _exitGate.SetActive(false); }
    }
}
