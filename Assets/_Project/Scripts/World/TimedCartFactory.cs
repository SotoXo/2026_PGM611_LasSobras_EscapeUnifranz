using System.Linq;
using EscapeUNIFRANZ.Hazards;
using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    public sealed class TimedCartFactory : MonoBehaviour, IZoneRuntimeInitializable
    {
        public const float ProductionSeconds=40f;
        public const int MapCapacity=6;
        public string factoryId;
        public WorkshopAssemblyAnimation[] stations;
        public bool IsProductionDisabled => runtime.Session != null && runtime.Session.State.IsWorldItemDiscovered("factory_disabled", factoryId);
        public int originalCars;
        public MiniAutoController[] cars;
        public Transform origin,exit;
        [System.Serializable]public sealed class DeliveryRoute
        {public WorkshopAssemblyAnimation station;public Transform[] points;}
        public DeliveryRoute[] routes;
        public MetalFactoryDoor door;
        public float emergenceSeconds=2f;
        public int Produced {get;private set;}
        public bool Emerging=>moving!=null;
        public float Elapsed {get;private set;}
        MiniAutoController moving;
        float emergence;
        int movingIndex;
        bool waitingForMachine;
        bool clearedSource;
        ZoneRuntimeContext runtime;
        // Older saves used reversed routes; restart only that old production record.
        string Key(int i)=>factoryId+"_delivery2_"+i;
        public void Initialize(ZoneRuntimeContext context)
        {
            runtime=context;Elapsed=0;Produced=0;moving=null;waitingForMachine=false;
            for(int i=0;i<cars.Length;i++)
            {
                bool made=context.Session.State.IsWorldItemDiscovered("factory_made",Key(i));
                bool dead=context.Session.State.IsWorldItemDiscovered("factory_dead",Key(i));
                if(made)Produced++;
                cars[i].gameObject.SetActive(made&&!dead&&!(factoryId=="floor_5"&&context.Session.State.FinalEscapeActive));
                if(made&&!dead)cars[i].transform.position=exit.position+Vector3.up*(i*.4f);
            }
            ApplyShutdown();
        }
        public bool DisableProduction()
        {
            if (runtime.Session == null) return false;
            bool changed = runtime.Session.State.DiscoverWorldItem("factory_disabled", factoryId);
            ApplyShutdown();
            return changed;
        }
        void ApplyShutdown()
        {
            if (!IsProductionDisabled) return;
            var owned = stations != null && stations.Length > 0 ? stations :
                routes?.Where(r => r != null && r.station != null).Select(r => r.station).Distinct().ToArray();
            if (owned != null) foreach (var station in owned) if (station != null) station.StopProduction();
            // Cancel a reserved robot that has not left its assembly machine yet.
            if (moving != null && waitingForMachine)
            {
                runtime.Session.State.DiscoverWorldItem("factory_dead", Key(movingIndex));
                moving.gameObject.SetActive(false);
                moving = null; waitingForMachine = false;
                if (door != null) door.CarPassing = false;
            }
        }
        void Update()=>Advance(Time.deltaTime);
        public void Advance(float seconds)
        {
            if(runtime.Session==null||runtime.GameplayMode!=null&&!runtime.GameplayMode.AllowsMovement||door.visual.forceRenderingOff)return;
            if(factoryId=="floor_5"&&runtime.Session.State.FinalEscapeActive){door.CarPassing=false;return;}
            seconds=Mathf.Max(0,seconds);
            ApplyShutdown();
            if(!IsProductionDisabled&&originalCars+Produced<MapCapacity&&Produced<cars.Length)Elapsed+=seconds;
            for(int i=0;i<Produced;i++)if(cars[i]!=moving&&!cars[i].gameObject.activeSelf)
                runtime.Session.State.DiscoverWorldItem("factory_dead",Key(i));
            if(moving!=null)
            {
                var station=routes!=null&&routes.Length>movingIndex?routes[movingIndex].station:null;
                if(!waitingForMachine&&!moving.gameObject.activeSelf)
                {runtime.Session.State.DiscoverWorldItem("factory_dead",Key(movingIndex));station?.FinishDelivery();moving=null;door.CarPassing=false;return;}
                if(waitingForMachine)
                {
                    if(station.CurrentFrame!=20)return;
                    waitingForMachine=false;ActivateCar();
                }
                var mover=moving.GetComponent<PatrolMover2D>();
                door.CarPassing=Vector2.Distance(moving.transform.position,door.transform.position)<2.2f;
                if(!clearedSource&&mover.DeliveryLeftSource)
                {
                    clearedSource=true;if(station!=null)station.FinishDelivery();
                    foreach(var body in moving.GetComponentsInChildren<Collider2D>(true))body.enabled=true;
                    door.AllowCart(moving);
                }
                if(!mover.DeliveryActive)
                {
                    foreach(var body in moving.GetComponentsInChildren<Collider2D>(true))body.enabled=true;
                    door.AllowCart(moving);moving.SetOperational(true);moving=null;door.CarPassing=false;Physics2D.SyncTransforms();
                }
                return;
            }
            if(IsProductionDisabled||originalCars+Produced>=MapCapacity||Produced>=cars.Length)return;
            if(Elapsed<ProductionSeconds)return;
            // Do not materialize a robot on the player or another car at the exit.
            if(Physics2D.OverlapBoxAll(exit.position+Vector3.up*.2f,new Vector2(.65f,.4f),0).Any(c=>!c.isTrigger))return;
            Elapsed=0;moving=cars[Produced];runtime.Session.State.DiscoverWorldItem("factory_made",Key(Produced));Produced++;
            movingIndex=Produced-1;emergence=0;
            var source=routes!=null&&routes.Length>movingIndex?routes[movingIndex].station:null;
            waitingForMachine=source!=null;
            if(waitingForMachine)source.BeginDelivery();else ActivateCar();
        }
        void ActivateCar()
        {
            clearedSource=false;moving.transform.position=RoutePosition(movingIndex,0);moving.gameObject.SetActive(true);
            moving.SetOperational(false);
            moving.SetFactoryMotion(Vector2.zero,false);
            var points=routes!=null&&routes.Length>movingIndex?routes[movingIndex].points.Select(p=>(Vector2)p.position).ToArray():new[]{(Vector2)origin.position,(Vector2)exit.position};
            moving.GetComponent<PatrolMover2D>().BeginDelivery(points,1.3f);
            foreach(var body in moving.GetComponentsInChildren<Collider2D>(true))body.enabled=false;
        }
        public Vector2 RoutePosition(int index,float progress)
        {
            var points=routes!=null&&routes.Length>index?routes[index].points:null;
            if(points==null||points.Length<2)return Vector2.Lerp(origin.position,exit.position,progress);
            float length=0;for(int i=1;i<points.Length;i++)length+=Vector2.Distance(points[i-1].position,points[i].position);
            float remaining=Mathf.Clamp01(progress)*length;
            for(int i=1;i<points.Length;i++)
            {float segment=Vector2.Distance(points[i-1].position,points[i].position);if(remaining<=segment)return Vector2.Lerp(points[i-1].position,points[i].position,segment>0?remaining/segment:1);remaining-=segment;}
            return points[points.Length-1].position;
        }
    }
}
