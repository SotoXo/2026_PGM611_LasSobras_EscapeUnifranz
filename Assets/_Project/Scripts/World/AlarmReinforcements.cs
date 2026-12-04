using System.Linq;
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
        string Key(int index) => "alarm_floor_" + floor + "_" + index;

        public void Initialize(ZoneRuntimeContext context)
        {
            runtime = context;
            activated = new bool[cars.Length];
            foreach (var car in cars) car.gameObject.SetActive(false);
            RetireFifthFloorResidents();
        }
        // The final escape uses five distributed guards in total, not five extra
        // robots on top of the residents and factory deliveries.
        void RetireFifthFloorResidents()
        {
            if (floor != 5 || runtime.Session?.State.FinalEscapeActive != true) return;
            foreach (var car in runtime.Zone.GetComponentsInChildren<MiniAutoController>())
                if (!cars.Contains(car)) car.gameObject.SetActive(false);
        }
        void Update() => Refresh();
        public void Refresh()
        {
            var state = runtime.Session?.State;
            RetireFifthFloorResidents();
            if (state == null || !state.FinalEscapeActive ||
                runtime.SceneFlow != null && runtime.SceneFlow.IsTransitioning ||
                runtime.Zone.GetComponentsInChildren<UStairway>().Any(s => !s.MapVisible) ||
                runtime.GameplayMode != null && !runtime.GameplayMode.AllowsMovement) return;
            for (int i = 0; i < cars.Length; i++)
            {
                var car = cars[i];
                if (activated[i])
                {
                    if (!car.gameObject.activeSelf) state.DiscoverWorldItem("alarm_enemy_dead", Key(i));
                    if (state.IsWorldItemDiscovered("alarm_enemy_dead", Key(i))) car.gameObject.SetActive(false);
                    continue;
                }
                if (state.IsWorldItemDiscovered("alarm_enemy_dead", Key(i))) continue;
                var point = posts[i];
                // A deferred spawn keeps stair/elevator arrivals clear of the player's body.
                if (runtime.SceneFlow != null && Vector2.Distance(point, runtime.SceneFlow.PlayerBody.position) < 1.5f) continue;
                if (!PostIsFree(point)) continue;
                car.transform.position = point;
                car.gameObject.SetActive(true);
                car.GetComponent<Rigidbody2D>().position = point;
                car.SetOperational(true, false, .8f);
                activated[i] = true;
                Physics2D.SyncTransforms();
            }
        }
        public static bool PostIsFree(Vector2 point) => !Physics2D.OverlapBoxAll(
            point + Vector2.up * .2f, new Vector2(.7f, .45f), 0)
            .Concat(Physics2D.OverlapCircleAll(point, .2f)).Any(c => !c.isTrigger);
    }
}
