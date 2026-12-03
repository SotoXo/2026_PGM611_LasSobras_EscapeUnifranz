using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.World;
using UnityEngine;

namespace EscapeUNIFRANZ.Hazards
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PatrolMover2D : MonoBehaviour, IZoneRuntimeInitializable, IEncounterResettable
    {
        [SerializeField] private PatrolPath2D path;
        [SerializeField, Min(0f)] private float patrolSpeed = 2f;
        [SerializeField, Min(0.01f)] private float arrivalDistance = 0.08f;

        private readonly PatrolRouteState route = new PatrolRouteState();
        private Rigidbody2D body;
        private GameplayModeController gameplayMode;
        private Transform chaseTarget;
        private float chaseSpeed;
        private Vector2 initialPosition;
        private Vector2? investigationPoint;
        private Transform investigationIgnore;
        private Vector2 navigationOffset;
        private readonly RaycastHit2D[] obstacles=new RaycastHit2D[12];
        public Vector2 Facing { get; private set; } = Vector2.down;
        public bool IsMoving { get; private set; }
        public bool MovementLocked { get; set; }
        private DetectionSensor2D[] facingSensors;
        [SerializeField, Min(0.2f)] private float navigationCellSize = 0.4f;
        [SerializeField, Min(0f)] private float waypointPauseSeconds = 0.25f;
        private readonly ObstacleRoute2D navigation = new ObstacleRoute2D();
        private Vector2 footprint;
        private float pauseUntil, blockedSince;
        public bool RouteBlocked { get; private set; }
        private Vector2[] delivery;
        private int deliveryIndex;
        private float deliverySpeed;
        public bool DeliveryActive=>delivery!=null&&deliveryIndex<delivery.Length;
        public bool DeliveryLeftSource=>delivery!=null&&deliveryIndex>=2;
        public void BeginDelivery(Vector2[] points,float speed)
        {
            if(body==null)Awake();
            delivery=points;deliveryIndex=1;deliverySpeed=Mathf.Max(.1f,speed);
            navigation.Clear();enabled=true;IsMoving=false;
            if(points.Length>1)Facing=(points[1]-body.position).normalized;
        }
        public void AdvanceDelivery(float seconds)
        {
            IsMoving=false;
            if(!DeliveryActive||body==null||gameplayMode!=null&&!gameplayMode.AllowsMovement)return;
            var goal=delivery[deliveryIndex];
            if(Vector2.Distance(body.position,goal)<.06f)
            {deliveryIndex++;navigation.Clear();if(!DeliveryActive){body.linearVelocity=Vector2.zero;return;}goal=delivery[deliveryIndex];}
            // The first step clears the production cabinet. From there use normal collision-aware navigation.
            var target=deliveryIndex==1?goal:navigation.Next(body.position+navigationOffset,goal+navigationOffset,footprint,transform,null,navigationCellSize,Time.time)-navigationOffset;
            var delta=target-body.position;float distance=Mathf.Min(delta.magnitude,deliverySpeed*Mathf.Max(0,seconds));
            if(distance<.0001f)return;
            var direction=delta.normalized;
            if(deliveryIndex>1)
            {
                var filter=ContactFilter2D.noFilter;filter.useTriggers=false;
                int count=body.Cast(direction,filter,obstacles,distance+.02f);
                for(int i=0;i<count;i++)if(obstacles[i].collider!=null&&obstacles[i].rigidbody!=body&&obstacles[i].collider.GetComponent<MetalFactoryDoor>()==null)
                    distance=Mathf.Min(distance,Mathf.Max(0,obstacles[i].distance-.02f));
            }
            Facing=direction;IsMoving=distance>.0001f;
            body.MovePosition(body.position+direction*distance);
            foreach(var detector in facingSensors)if(detector.transform!=transform)detector.Face(direction);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            initialPosition = body.position;
            foreach (var collider in GetComponentsInChildren<Collider2D>())
                if (!collider.isTrigger && collider.attachedRigidbody == body)
                {
                    footprint = Vector2.Max(footprint, collider.bounds.size);
                    navigationOffset=(Vector2)collider.bounds.center-body.position;
                }
            if(footprint==Vector2.zero)footprint=new Vector2(.3f,.3f);
            footprint += Vector2.one * .02f;
            facingSensors=GetComponentsInChildren<DetectionSensor2D>(true);
        }

        public void Initialize(ZoneRuntimeContext context)
        {
            gameplayMode = context.GameplayMode;
        }

        private void FixedUpdate()
        {
            if(DeliveryActive){AdvanceDelivery(Time.fixedDeltaTime);return;}
            if(MovementLocked){if(body!=null)body.linearVelocity=Vector2.zero;IsMoving=false;return;}
            IsMoving = false;
            if (body == null || gameplayMode == null ||
                (gameplayMode.CurrentMode != GameplayMode.Explore &&
                 gameplayMode.CurrentMode != GameplayMode.Encounter))
            {
                return;
            }

            Vector2 destination;
            float speed;
            if (chaseTarget != null)
            {
                destination = chaseTarget.position;
                speed = chaseSpeed;
            }
            else if (investigationPoint.HasValue) { destination=investigationPoint.Value; speed=chaseSpeed; }
            else if (path != null && path.Count > 0)
            {
                destination = path.GetPoint(route.Index);
                speed = patrolSpeed;
                if ((destination - body.position).sqrMagnitude <= arrivalDistance * arrivalDistance)
                {
                    route.Advance(path.Count, path.PingPong);
                    navigation.Clear(); pauseUntil=Time.time+waypointPauseSeconds;
                    destination = path.GetPoint(route.Index);
                }
            }
            else
            {
                return;
            }

            if (Time.time < pauseUntil) return;
            destination = navigation.Next(body.position+navigationOffset, destination+navigationOffset, footprint, transform, chaseTarget!=null?chaseTarget:investigationIgnore,
                navigationCellSize, Time.time)-navigationOffset;
            Vector2 delta=destination-body.position;
            float distance=Mathf.Min(delta.magnitude,speed*Time.fixedDeltaTime);
            if (distance<0.001f) {
                if (blockedSince <= 0f) blockedSince=Time.time;
                RouteBlocked=Time.time-blockedSince>2f;
                if (RouteBlocked && chaseTarget==null && !investigationPoint.HasValue && path!=null) {
                    route.Advance(path.Count,path.PingPong); navigation.Clear(); blockedSince=Time.time;
                }
                return;
            }
            
            Vector2 direction=delta.normalized;
            var filter=ContactFilter2D.noFilter; filter.useTriggers=false;
            int count=body.Cast(direction,filter,obstacles,distance+0.04f);
            float allowed=distance;
            for(int i=0;i<count;i++) if (obstacles[i].collider!=null && obstacles[i].rigidbody!=body &&
                !(GetComponent<MiniAutoController>()!=null&&obstacles[i].collider.GetComponent<MetalFactoryDoor>()!=null))
                allowed=Mathf.Min(allowed,Mathf.Max(0f,obstacles[i].distance-0.04f));
            if (allowed>0f)
            {
                blockedSince=0f; RouteBlocked=false;
                IsMoving = true;
                Facing=direction; body.MovePosition(body.position+direction*allowed);
                foreach(var detector in facingSensors) if (detector.transform!=transform) detector.Face(direction);
            }
            else { if(blockedSince<=0f) blockedSince=Time.time; RouteBlocked=Time.time-blockedSince>2f; }
        }

        public void SetChaseTarget(Transform target, float speed)
        {
            if (chaseTarget != target) navigation.Clear();
            chaseTarget = target;
            investigationPoint=null;
            investigationIgnore=null;
            chaseSpeed = Mathf.Max(0f, speed);
        }

        public void ResumePatrol()
        {
            navigation.Clear();
            chaseTarget = null;
            investigationPoint=null;
            investigationIgnore=null;
        }
        public void Investigate(Vector2 point,float speed,Transform ignoredTarget=null)
        { if(!investigationPoint.HasValue || Vector2.Distance(investigationPoint.Value,point)>.2f || investigationIgnore!=ignoredTarget)navigation.Clear(); chaseTarget=null; investigationPoint=point;investigationIgnore=ignoredTarget; chaseSpeed=Mathf.Max(0f,speed); }

        public void ResetEncounter()
        {
            delivery=null;
            IsMoving = false;
            chaseTarget = null;
            investigationPoint=null;
            investigationIgnore=null;
            route.Reset(); pauseUntil=blockedSince=0f; RouteBlocked=false; navigation.Clear();
            if (body != null)
            {
                body.position = initialPosition;
                body.linearVelocity = Vector2.zero;
            }
        }
    }
}
