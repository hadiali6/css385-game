using System;
using UnityEngine;

namespace ActionPlatformer
{
    // Numeric values are consumed by existing Animator Controllers.
    public enum EnemyState { Idle, Patrol, Chase, Windup, Attack, Cooldown, Stagger, Dead }
    public enum EnemyBehavior { Idle, Patrol, Alert, Attack }

    [RequireComponent(typeof(CapsuleCollider), typeof(EnemyPerception), typeof(EnemyPatrolRoute))]
    public sealed class EnemyController : MonoBehaviour, IDamageable
    {
        [Header("Archetype")]
        [SerializeField] private bool _flying;
        [SerializeField] private float _maxHealth=36f;
        [SerializeField] private float _moveSpeed=3.5f;
        [SerializeField] private float _staggerThreshold=10f;
        [SerializeField] private float _staggerDuration=0.45f;
        [Header("Imported Attack (optional; legacy flyers unchanged)")]
        [SerializeField] private EnemyAttackProfile _attackProfile;
        private float _attackStartedAt = -1f;
        public EnemyAttackProfile AttackProfile => _attackProfile;
        public bool HasAnimatedAttack => !_flying && _attackProfile != null;
        public float AttackElapsed => _attackStartedAt < 0f ? 0f : Mathf.Max(0f, Time.time - _attackStartedAt);
        public float AttackNormalizedTime => HasAnimatedAttack ? _attackProfile.NormalizedTime(AttackElapsed) : 0f;
        public int PresentationRevision { get; private set; }
        [Header("Attack")]
        [SerializeField] private float _attackRange=2.2f;
        [SerializeField] private float _damage=14f;
        [SerializeField] private float _windup=0.6f;
        [SerializeField] private float _activeDuration=0.25f;
        [SerializeField] private float _cooldown=1.2f;
        [SerializeField] private float _attackStep=3f;
        [SerializeField] private float _turnSpeed=240f;
        [SerializeField] private SwordHitbox _sword;
        [SerializeField] private BruteArmHitbox _arms;
        [SerializeField] private Transform _weaponSocket;
        [SerializeField] private Transform _slash;
        [SerializeField] private GameObject _telegraph;
        [Header("Flying")]
        [SerializeField] private float _hoverHeight=3f;
        [SerializeField] private float _hoverAmplitude=0.2f;
        [SerializeField] private float _diveSpeed=11f;
        [SerializeField] private LayerMask _wallMask=1;
        [SerializeField] private Transform _modelRoot;
        [Header("Patrol / Investigation")]
        [SerializeField, Min(0f)] private float _initialIdleDuration = 1.5f;
        [SerializeField, Min(0f)] private float _lostSightGrace = 0.75f;
        [SerializeField, Min(0.1f)] private float _searchDuration = 3f;
        [SerializeField, Min(1f)] private float _travelTimeout = 8f;
        [SerializeField, Min(0.05f)] private float _patrolStoppingDistance = 0.25f;
        [SerializeField, Min(0.02f)] private float _pathInterval = 0.15f;
        [SerializeField, Min(0f)] private float _searchTurnSpeed = 90f;
        private EnemyPerception _perception;
        private EnemyPatrolRoute _route;
        private UnityEngine.AI.NavMeshPath _path;
        private Vector3 _lastSeenPosition, _patrolDestination;
        private float _lastSeenAt = -100f, _nextSense, _idleDuration, _travelStartedAt, _searchStartedAt = -1f;
        private float _combatStoppingDistance;
        private int _waypointIndex, _failedWaypoints;
        private bool _targetVisible, _hasMemory, _hasPatrolDestination;
        public EnemyBehavior Behavior { get; private set; }
        public bool TargetVisible => _targetVisible;
        public bool HasTargetMemory => _hasMemory;
        public Vector3 LastSeenPosition => _lastSeenPosition;
        public bool IsInvestigating => Behavior == EnemyBehavior.Alert && !_targetVisible && _hasMemory;
        private UnityEngine.AI.NavMeshAgent _agent;
        private CapsuleCollider _collider;
        private PlayerHealth _target;
        private Vector3 _home, _lockedTarget, _attackDirection;
        private Bounds _roomBounds;
        private Quaternion _weaponRest;
        private Vector3 _modelRest;
        private float _health, _poiseDamage, _stateAt, _nextPath;
        private bool _engaged;
        public EnemyState State { get; private set; }
        public CombatTeam Team => CombatTeam.Enemy;
        public bool IsAlive => _health>0f && State!=EnemyState.Dead;
        public float Health => _health;
        public bool IsFlying => _flying;
        public float StateAge => Time.time - _stateAt;
        public float WindupDuration => _windup;
        public float AttackDuration => _activeDuration;
        public float CooldownDuration => _cooldown;
        public event Action<EnemyController> Died;

        private void Awake()
        {
            _agent=GetComponent<UnityEngine.AI.NavMeshAgent>(); _collider=GetComponent<CapsuleCollider>();
            _perception=GetComponent<EnemyPerception>(); _route=GetComponent<EnemyPatrolRoute>();
            _path=new UnityEngine.AI.NavMeshPath();
            if (HasAnimatedAttack)
            {
                _windup = _attackProfile.Windup; _activeDuration = _attackProfile.Active;
                _cooldown = _attackProfile.Recovery; _attackRange = _attackProfile.Reach;
                _damage = _attackProfile.Damage; _attackStep = _attackProfile.StepSpeed;
            }
            if (_agent != null) _combatStoppingDistance = _agent.stoppingDistance;
            if(_weaponSocket!=null) _weaponRest=_weaponSocket.localRotation;
            if(_modelRoot!=null) _modelRest=_modelRoot.localPosition;
            _health=_maxHealth; _home=transform.position;
            Effects(false,false);
        }
        private void OnDisable()
        {
            EndSwing(); Effects(false, false); StopAgent();
            _engaged=false; ClearMemory(); _hasPatrolDestination=false;
        }
        private void ClearMemory()
        {
            _targetVisible=false; _hasMemory=false; _lastSeenAt=-100f;
            _lastSeenPosition=Vector3.zero; _searchStartedAt=-1f;
        }
        private void EndSwing() { if(_sword!=null) _sword.EndSwing(); if(_arms!=null) _arms.EndSwing(); }
        public void Engage(PlayerHealth player,Bounds room)
        {
            _target=player; _roomBounds=room; _home=transform.position; _engaged=true;
            ClearMemory(); _waypointIndex=0; _failedWaypoints=0; _hasPatrolDestination=false;
            _nextSense=_nextPath=0f; _idleDuration=_initialIdleDuration;
            if (_flying) _home.y=room.min.y+_hoverHeight;
            if(_agent!=null && _agent.enabled)
            {
                _agent.speed=_moveSpeed; _agent.updateRotation=false;
                var filter=new UnityEngine.AI.NavMeshQueryFilter { agentTypeID=_agent.agentTypeID, areaMask=_agent.areaMask };
                if(UnityEngine.AI.NavMesh.SamplePosition(transform.position,out var hit,2f,filter)) _agent.Warp(hit.position);
                else Debug.LogError(name+" has no matching NavMesh at its spawn.");
            }
            SetState(EnemyState.Idle);
        }
        public void ResetEnemy(Vector3 position,Quaternion rotation)
        {
            _engaged=false; _target=null; _health=_maxHealth; _poiseDamage=0f;
            ClearMemory(); _waypointIndex=_failedWaypoints=0; _hasPatrolDestination=false;
            _nextSense=_nextPath=0f; _travelStartedAt=0f; _idleDuration=_initialIdleDuration;
            if(_agent!=null && _agent.enabled) { if(_agent.isOnNavMesh) _agent.ResetPath(); _agent.enabled=false; }
            transform.SetPositionAndRotation(position,rotation);
            if(_agent!=null) { _agent.stoppingDistance=_combatStoppingDistance; _agent.enabled=true; }
            if(_collider!=null) _collider.enabled=true;
            if(_modelRoot!=null) { _modelRoot.localPosition=_modelRest; _modelRoot.localRotation=Quaternion.identity; }
            if(_weaponSocket!=null) _weaponSocket.localRotation=_weaponRest;
            SetState(EnemyState.Idle);
        }
private void Update()
        {
            if(!_engaged) return;
            float age=Time.time-_stateAt;
            if(State==EnemyState.Dead)
            {
                if (_modelRoot!=null) _modelRoot.localRotation=Quaternion.Slerp(_modelRoot.localRotation,Quaternion.Euler(0,0,80),Time.deltaTime*8f);
                if(age>1f) gameObject.SetActive(false);
                return;
            }
            if (_target==null || !_target.IsAlive)
            {
                ClearMemory(); EndSwing(); Effects(false,false); StopAgent();
                if (State!=EnemyState.Idle) SetState(EnemyState.Idle);
                return;
            }
            SenseTarget();
            if (HasAnimatedAttack && _attackStartedAt >= 0f &&
                (State == EnemyState.Windup || State == EnemyState.Attack || State == EnemyState.Cooldown))
            {
                TickAnimatedAttack();
                return;
            }
            switch(State)
            {
                case EnemyState.Idle:
                    if (_targetVisible) { SetState(EnemyState.Chase); break; }
                    if (_flying) HoverInPlace();
                    if (age>=_idleDuration && _route!=null && _route.Count>0)
                    { _failedWaypoints=0; _hasPatrolDestination=false; SetState(EnemyState.Patrol); }
                    break;
                case EnemyState.Patrol:
                    if (_targetVisible) { SetState(EnemyState.Chase); break; }
                    TickPatrol(); break;
                case EnemyState.Chase:
                    TickAlert(); break;
                case EnemyState.Windup:
                    // Observations, not a hidden target's live position. Final third is committed.
                    if(age<_windup*0.66f && _targetVisible)
                    { Face(_lastSeenPosition-transform.position); _lockedTarget=_lastSeenPosition; }
                    if(_weaponSocket!=null) _weaponSocket.localRotation=_weaponRest*Quaternion.Euler(-65f,0f,0f);
                    if(age>=_windup)
                        SetState(_perception!=null && _perception.HasLineOfSight(_target.transform,_lockedTarget+Vector3.up)
                            ? EnemyState.Attack : EnemyState.Cooldown);
                    break;
                case EnemyState.Attack:
                    float phase=Mathf.Clamp01(age/_activeDuration);
                    if(_weaponSocket!=null) _weaponSocket.localRotation=_weaponRest*Quaternion.Euler(Mathf.Lerp(-65f,65f,phase),Mathf.Lerp(-60f,60f,phase),0);
                    if(_slash!=null) _slash.localRotation=Quaternion.Euler(0,Mathf.Lerp(-70,70,phase),0);
                    if(_flying) FlyStep(_attackDirection*_diveSpeed*Time.deltaTime);
                    else if(_agent!=null && _agent.enabled && _agent.isOnNavMesh) _agent.Move(_attackDirection*_attackStep*Time.deltaTime);
                    if(_sword!=null) _sword.Sample();
                    if(age>=_activeDuration) SetState(EnemyState.Cooldown);
                    break;
                case EnemyState.Cooldown:
                    if(_flying) HoverInPlace();
                    if(age>=_cooldown) { if (_hasMemory) SetState(EnemyState.Chase); else ReturnToPatrol(); }
                    break;
                case EnemyState.Stagger:
                    if(age>=_staggerDuration) SetState(EnemyState.Cooldown);
                    break;
            }
        }
        private void TickAnimatedAttack()
        {
            float elapsed = AttackElapsed;
            if (elapsed < _windup)
            {
                if (elapsed < _windup * _attackProfile.CommitFraction && _targetVisible)
                {
                    Face(Quaternion.AngleAxis(_attackProfile.AttackFacingOffset, Vector3.up) * (_lastSeenPosition - transform.position));
                    _lockedTarget = _lastSeenPosition;
                }
                return;
            }
            if (elapsed < _windup + _activeDuration)
            {
                if (State == EnemyState.Windup)
                {
                    bool clear = _perception != null && _perception.HasLineOfSight(_target.transform, _lockedTarget + Vector3.up);
                    SetState(clear ? EnemyState.Attack : EnemyState.Cooldown);
                    _stateAt = _attackStartedAt + _windup;
                }
                if (State == EnemyState.Attack)
                {
                    if (_sword != null) _sword.Sample();
                    if (_agent != null && _agent.enabled && _agent.isOnNavMesh && _attackStep > 0f)
                        _agent.Move(_attackDirection * _attackStep * Time.deltaTime);
                }
                return;
            }
            if (State != EnemyState.Cooldown)
            { SetState(EnemyState.Cooldown); _stateAt = _attackStartedAt + _windup + _activeDuration; }
            if (elapsed >= _windup + _activeDuration + _cooldown)
            {
                _attackStartedAt = -1f;
                if (_hasMemory) SetState(EnemyState.Chase); else ReturnToPatrol();
            }
        }
        private void SenseTarget()
        {
            if (Time.time<_nextSense) return;
            _nextSense=Time.time+(_perception!=null ? _perception.Interval : _pathInterval);
            _targetVisible=_perception!=null && InsideRoom(_target.transform.position) && _perception.CanSee(_target.transform);
            if (!_targetVisible) return;
            _lastSeenPosition=_target.transform.position; _lastSeenAt=Time.time;
            _hasMemory=true; _searchStartedAt=-1f; _travelStartedAt=Time.time;
        }
        private bool InsideRoom(Vector3 position)
        {
            return position.x>=_roomBounds.min.x && position.x<=_roomBounds.max.x
                && position.z>=_roomBounds.min.z && position.z<=_roomBounds.max.z;
        }
        private void TickPatrol()
        {
            if (_route==null || _route.Count==0) { ReturnToPatrol(); return; }
            if (!_hasPatrolDestination)
            {
                if (!_route.TryGetWaypoint(_waypointIndex,out var point) || !InsideRoom(point)) { SkipWaypoint(); return; }
                if (!_flying && !TryNavigationPoint(point,out point)) { SkipWaypoint(); return; }
                if (_flying) point.y=Mathf.Clamp(point.y,_roomBounds.min.y+1f,_roomBounds.max.y-2f);
                _patrolDestination=point; _hasPatrolDestination=true; _travelStartedAt=Time.time; _nextPath=0f;
            }
            MoveTowards(_patrolDestination);
            Vector3 direction=_agent!=null && _agent.enabled && _agent.isOnNavMesh && _agent.hasPath
                ? _agent.steeringTarget-transform.position : _patrolDestination-transform.position;
            Face(direction);
            Vector3 delta=_patrolDestination-transform.position; if (!_flying) delta.y=0f;
            bool arrived=delta.magnitude<=_route.ArrivalDistance;
            if (_agent!=null && _agent.enabled && _agent.isOnNavMesh) arrived=arrived && !_agent.pathPending;
            if (arrived)
            {
                _waypointIndex=(_waypointIndex+1)%_route.Count; _hasPatrolDestination=false;
                _idleDuration=_route.IdleDuration; SetState(EnemyState.Idle);
            }
            else if (Time.time-_travelStartedAt>=_travelTimeout) SkipWaypoint();
        }
        private bool TryNavigationPoint(Vector3 target, out Vector3 position)
        {
            position=target;
            if (_agent==null || !_agent.enabled || !_agent.isOnNavMesh) return false;
            var filter=new UnityEngine.AI.NavMeshQueryFilter { agentTypeID=_agent.agentTypeID, areaMask=_agent.areaMask };
            if (!UnityEngine.AI.NavMesh.SamplePosition(target,out var hit,2f,filter) || !InsideRoom(hit.position)) return false;
            if (!_agent.CalculatePath(hit.position,_path) || _path.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete) return false;
            position=hit.position; return true;
        }
        private void SkipWaypoint()
        {
            _hasPatrolDestination=false; StopAgent();
            if (_route==null || _route.Count==0) { ReturnToPatrol(); return; }
            _waypointIndex=(_waypointIndex+1)%_route.Count;
            if (++_failedWaypoints>=_route.Count) ReturnToPatrol();
        }
        private void TickAlert()
        {
            if (!_hasMemory) { ReturnToPatrol(); return; }
            if (_targetVisible)
            {
                if (_agent!=null && _agent.enabled) _agent.stoppingDistance=_combatStoppingDistance;
                Face(_lastSeenPosition-transform.position);
                Vector3 destination=_lastSeenPosition; if (_flying) destination.y=_home.y;
                MoveTowards(destination);
                Vector3 to=_lastSeenPosition-transform.position; Vector3 flat=to; flat.y=0f;
                bool reachable=_flying ? flat.magnitude<7f : flat.magnitude<=_attackRange && Mathf.Abs(to.y)<1.8f;
                if (reachable && _perception.HasLineOfSight(_target.transform,_perception.TargetPoint(_target.transform))) SetState(EnemyState.Windup);
                return;
            }
            // Do not consult the hidden player's transform while investigating.
            Vector3 remembered=_lastSeenPosition; if (_flying) remembered.y=_home.y;
            if (_agent!=null && _agent.enabled) _agent.stoppingDistance=_patrolStoppingDistance;
            if (_searchStartedAt<0f)
            {
                MoveTowards(remembered); Face(remembered-transform.position);
                Vector3 delta=remembered-transform.position; if (!_flying) delta.y=0f;
                bool reached=delta.magnitude<=(_route!=null ? _route.ArrivalDistance : _patrolStoppingDistance+0.1f);
                if (Time.time-_lastSeenAt>=_lostSightGrace && (reached || Time.time-_travelStartedAt>=_travelTimeout))
                { _searchStartedAt=Time.time; StopAgent(); }
            }
            else
            {
                transform.rotation=Quaternion.AngleAxis(_searchTurnSpeed*Time.deltaTime,Vector3.up)*transform.rotation;
                if (_flying) HoverInPlace();
                if (Time.time-_searchStartedAt>=_searchDuration) { ClearMemory(); ReturnToPatrol(); }
            }
        }
        private void ReturnToPatrol()
        {
            ClearMemory(); _hasPatrolDestination=false;
            _idleDuration=_route!=null ? _route.IdleDuration : _initialIdleDuration;
            SetState(EnemyState.Idle);
        }
        private void HoverInPlace()
        {
            MoveTowards(new Vector3(transform.position.x,_home.y+Mathf.Sin(Time.time*2f)*_hoverAmplitude,transform.position.z));
        }
        private void MoveTowards(Vector3 target)
        {
            target.x=Mathf.Clamp(target.x,_roomBounds.min.x+1f,_roomBounds.max.x-1f);
            target.z=Mathf.Clamp(target.z,_roomBounds.min.z+1f,_roomBounds.max.z-1f);
            if(_flying)
            {
                target.y=Mathf.Max(_roomBounds.min.y+1f,target.y);
                FlyStep(Vector3.ClampMagnitude(target-transform.position,_moveSpeed*Time.deltaTime));
            }
            else if(_agent!=null && _agent.enabled && _agent.isOnNavMesh && Time.time>=_nextPath)
            {
                _nextPath=Time.time+_pathInterval;
                if (TryNavigationPoint(target,out _)) { _agent.SetPath(_path); _agent.isStopped=false; }
                else { _agent.isStopped=true; _agent.ResetPath(); }
            }
        }
        private void FlyStep(Vector3 step)
        {
            if (step.sqrMagnitude<0.000001f) return;
            Vector3 origin=transform.position+_collider.center;
            float radius=_collider.radius;
            if(Physics.SphereCast(origin,radius,step.normalized,out var hit,step.magnitude+0.05f,_wallMask,QueryTriggerInteraction.Ignore))
                step=step.normalized*Mathf.Max(0,hit.distance-0.05f);
            Vector3 position=transform.position+step;
            position.x=Mathf.Clamp(position.x,_roomBounds.min.x+1,_roomBounds.max.x-1);
            position.z=Mathf.Clamp(position.z,_roomBounds.min.z+1,_roomBounds.max.z-1);
            position.y=Mathf.Clamp(position.y,_roomBounds.min.y+0.25f,_roomBounds.max.y-2f);
            transform.position=position;
        }
        private void Face(Vector3 direction)
        {
            direction.y=0f;
            if(direction.sqrMagnitude>0.001f) transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),_turnSpeed*Time.deltaTime);
        }
        private void StopAgent() { if(_agent!=null && _agent.enabled && _agent.isOnNavMesh) _agent.isStopped=true; }
        private void Effects(bool telegraph,bool slash) { if(_telegraph!=null) _telegraph.SetActive(telegraph); if(_slash!=null) _slash.gameObject.SetActive(slash); }
        private void SetState(EnemyState next)
        {
            State=next; _stateAt=Time.time; EndSwing(); Effects(next==EnemyState.Windup,next==EnemyState.Attack);
            PresentationRevision++;
            if (HasAnimatedAttack)
            {
                if (next == EnemyState.Windup) _attackStartedAt = Time.time;
                else if (next != EnemyState.Attack && next != EnemyState.Cooldown) _attackStartedAt = -1f;
            }
            switch (next)
            {
                case EnemyState.Idle: Behavior=EnemyBehavior.Idle; break;
                case EnemyState.Patrol: Behavior=EnemyBehavior.Patrol; break;
                case EnemyState.Chase: Behavior=EnemyBehavior.Alert; break;
                case EnemyState.Windup:
                case EnemyState.Attack:
                case EnemyState.Cooldown: Behavior=EnemyBehavior.Attack; break;
            }
            if(next==EnemyState.Windup) _lockedTarget=_lastSeenPosition;
            if (_agent!=null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.stoppingDistance=next==EnemyState.Patrol ? _patrolStoppingDistance : _combatStoppingDistance;
                if(next!=EnemyState.Chase && next!=EnemyState.Patrol) { _agent.isStopped=true; _agent.ResetPath(); }
            }
            _nextPath=0f;
            if (HasAnimatedAttack && _agent != null)
                _agent.speed = next == EnemyState.Patrol ? _attackProfile.PatrolSpeed : _moveSpeed;
            if(next==EnemyState.Attack)
            {
                _attackDirection=_flying?(_lockedTarget-transform.position).normalized:transform.forward;
                if(_sword!=null) _sword.BeginSwing(_damage);
                if(_arms!=null) _arms.BeginSwing(_damage);
            }
            else if(_weaponSocket!=null) _weaponSocket.localRotation=_weaponRest;
        }
        public void TakeDamage(float damage,Vector3 direction,GameObject source)
        {
            if(!IsAlive || damage<=0f) return;
            _health=Mathf.Max(0,_health-damage); _poiseDamage+=damage;
            if(_health<=0f)
            {
                SetState(EnemyState.Dead); _collider.enabled=false;
                if(_agent!=null) _agent.enabled=false;
                var killer=source!=null?source.GetComponentInParent<PlayerHealth>():null;
                if(killer!=null) killer.RecoverOnKill();
                Died?.Invoke(this);
            }
            else
            {
                if (_engaged && source!=null && InsideRoom(source.transform.position))
                {
                    _lastSeenPosition=source.transform.position; _lastSeenAt=Time.time;
                    _hasMemory=true; _targetVisible=false; _searchStartedAt=-1f; _travelStartedAt=Time.time;
                    if (State==EnemyState.Idle || State==EnemyState.Patrol) SetState(EnemyState.Chase);
                }
                if(_poiseDamage>=_staggerThreshold) { _poiseDamage=0f; SetState(EnemyState.Stagger); }
            }
        }
        private void OnDrawGizmosSelected()
        {
            if (!_hasMemory) return;
            Gizmos.color=Color.magenta;
            Gizmos.DrawWireSphere(_lastSeenPosition,0.35f);
            Gizmos.DrawLine(transform.position,_lastSeenPosition);
        }
    }
}
