using System.Collections.Generic;
using UnityEngine;

namespace ActionPlatformer
{
    public sealed class SwordHitbox : MonoBehaviour
    {
        [SerializeField] private Transform _owner;
        [SerializeField] private CombatTeam _team;
        [SerializeField] private Vector3 _localCenter = new Vector3(0f, 1f, 1.2f);
        [SerializeField] private float _radius = 0.9f;
        [SerializeField] private LayerMask _targetMask = 4;
        [SerializeField] private LayerMask _wallMask = 1;
        [SerializeField] private float _arcAngle = 160f;
        [Header("Optional Imported Blade")]
        [SerializeField] private Transform _bladeBase, _bladeTip;
        private readonly HashSet<IDamageable> _hit = new HashSet<IDamageable>();
        private float _damage;
        private bool _sampleRequested;
        private Vector3 _previousBase, _previousTip;
        public bool Active { get; private set; }
        public void BeginSwing(float damage)
        {
            _damage=damage; _hit.Clear(); Active=true;
            if(_bladeBase!=null && _bladeTip!=null) { _previousBase=_bladeBase.position; _previousTip=_bladeTip.position; }
        }
        public void EndSwing() { Active=false; _sampleRequested=false; }
        private void OnDisable() { EndSwing(); }
        public void Sample()
        {
            if (!Active || _owner == null) return;
            if (_bladeBase!=null && _bladeTip!=null) { _sampleRequested=true; return; }
            Vector3 center=_owner.TransformPoint(_localCenter);
            Vector3 origin=_owner.position+Vector3.up*_localCenter.y;
            foreach(var collider in Physics.OverlapSphere(center,_radius,_targetMask,QueryTriggerInteraction.Ignore))
                ApplyHit(collider,center,origin);
        }
        private void LateUpdate()
        {
            if(!Active || !_sampleRequested || _owner==null || _bladeBase==null || _bladeTip==null) return;
            _sampleRequested=false;
            Vector3 origin=_owner.position+Vector3.up*_localCenter.y;
            Vector3 start=_bladeBase.position, end=_bladeTip.position;
            SampleCapsule(start,end,origin);
            SampleCapsule(_previousBase,start,origin);
            SampleCapsule(_previousTip,end,origin);
            SampleCapsule((_previousBase+_previousTip)*0.5f,(start+end)*0.5f,origin);
            _previousBase=start; _previousTip=end;
        }
        private void SampleCapsule(Vector3 start,Vector3 end,Vector3 origin)
        {
            foreach(var collider in Physics.OverlapCapsule(start,end,_radius,_targetMask,QueryTriggerInteraction.Ignore))
                ApplyHit(collider,end,origin);
        }
        private void ApplyHit(Collider collider,Vector3 center,Vector3 origin)
        {
            if(collider.transform.IsChildOf(_owner)) return;
            Vector3 point=collider.ClosestPoint(center);
            Vector3 flat=point-origin; flat.y=0f;
            if(flat.sqrMagnitude > 0.01f && Vector3.Angle(_owner.forward,flat)>_arcAngle*0.5f) return;
            if(Physics.Linecast(origin,point,_wallMask,QueryTriggerInteraction.Ignore)) return;
            foreach(var component in collider.GetComponentsInParent<MonoBehaviour>())
                if(component is IDamageable target && target.Team!=_team && target.IsAlive && _hit.Add(target))
                    target.TakeDamage(_damage,_owner.forward,_owner.gameObject);
        }
        private void OnDrawGizmosSelected()
        {
            if(_owner==null) return;
            Gizmos.color=Active?Color.red:Color.yellow;
            if(_bladeBase!=null && _bladeTip!=null)
            {
                Gizmos.DrawLine(_bladeBase.position,_bladeTip.position);
                Gizmos.DrawWireSphere(_bladeBase.position,_radius); Gizmos.DrawWireSphere(_bladeTip.position,_radius);
            }
            else Gizmos.DrawWireSphere(_owner.TransformPoint(_localCenter),_radius);
        }
    }
}
