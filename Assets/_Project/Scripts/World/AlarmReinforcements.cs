using System;
using EscapeUNIFRANZ.Hazards;
using UnityEngine;

namespace EscapeUNIFRANZ.World
{
    public sealed class AlarmReinforcements : MonoBehaviour, IZoneRuntimeInitializable
    {
        public const int Capacity = 5;
        public int floor;
        public MiniAutoController[] cars;
        public Vector2[] posts;
        ZoneRuntimeContext runtime;
        bool[] activated;
        bool[] defeated;
        string[] keys;
        MiniAutoController[] residents;
        UStairway[] stairs;
        Rigidbody2D[] bodies;
        float nextRefresh;
        static readonly Collider2D[] postOverlaps=new Collider2D[32];

        public void Initialize(ZoneRuntimeContext context)
        {
            runtime = context;
            nextRefresh=0;
            activated = new bool[cars.Length];
            defeated = new bool[cars.Length];
            keys=new string[cars.Length];bodies=new Rigidbody2D[cars.Length];
            for(int i=0;i<cars.Length;i++){keys[i]="alarm_floor_"+floor+"_"+i;bodies[i]=cars[i].GetComponent<Rigidbody2D>();}
            residents=context.Zone.GetComponentsInChildren<MiniAutoController>(true);
            stairs=context.Zone.GetComponentsInChildren<UStairway>(true);
            foreach (var car in cars) car.gameObject.SetActive(false);
            RetireFifthFloorResidents();
        }
        // The final escape uses five distributed guards in total, not five extra
        // robots on top of the residents and factory deliveries.
        void RetireFifthFloorResidents()
        {
            if (floor != 5 || runtime.Session?.State.FinalEscapeActive != true) return;
            foreach (var car in residents)
                if (car!=null&&car.gameObject.activeSelf&&Array.IndexOf(cars,car)<0) car.gameObject.SetActive(false);
        }
        void Update(){if(Time.unscaledTime<nextRefresh)return;nextRefresh=Time.unscaledTime+.1f;Refresh();}
        public void Refresh()
        {
            var state = runtime.Session?.State;
            RetireFifthFloorResidents();
            if (state == null || !state.FinalEscapeActive ||
                runtime.SceneFlow != null && runtime.SceneFlow.IsTransitioning ||
                runtime.GameplayMode != null && !runtime.GameplayMode.AllowsMovement) return;
            foreach(var stair in stairs)if(stair!=null&&!stair.MapVisible)return;
            for (int i = 0; i < cars.Length; i++)
            {
                var car = cars[i];
                if(defeated[i]){if(car.gameObject.activeSelf)car.gameObject.SetActive(false);continue;}
                if (activated[i])
                {
                    if (!car.gameObject.activeSelf){state.DiscoverWorldItem("alarm_enemy_dead", keys[i]);defeated[i]=true;}
                    continue;
                }
                if (state.IsWorldItemDiscovered("alarm_enemy_dead", keys[i])){defeated[i]=true;continue;}
                var point = posts[i];
                // A deferred spawn keeps stair/elevator arrivals clear of the player's body.
                if (runtime.SceneFlow != null && Vector2.Distance(point, runtime.SceneFlow.PlayerBody.position) < 1.5f) continue;
                if (!PostIsFree(point)) continue;
                car.transform.position = point;
                car.gameObject.SetActive(true);
                bodies[i].position = point;
                car.SetOperational(true, false, .8f);
                activated[i] = true;
                Physics2D.SyncTransforms();
            }
        }
        public static bool PostIsFree(Vector2 point)
        {
            var filter=ContactFilter2D.noFilter;filter.useTriggers=false;
            return Physics2D.OverlapBox(point+Vector2.up*.2f,new Vector2(.7f,.45f),0,filter,postOverlaps)==0&&
                Physics2D.OverlapCircle(point,.2f,filter,postOverlaps)==0;
        }
    }
}
