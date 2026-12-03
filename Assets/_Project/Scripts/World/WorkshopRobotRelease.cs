using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Hazards;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    public sealed class WorkshopRobotRelease : MonoBehaviour,IZoneRuntimeInitializable
    {
        public WorkshopAssemblyAnimation station;
        public MiniAutoController cart;
        public Transform door,exit;
        public float emergenceSeconds=1.1f;
        public bool Released {get;private set;}
        public bool Emerging {get;private set;}
        private ZoneRuntimeContext runtime;
        private float elapsed;
        public void Initialize(ZoneRuntimeContext context)
        {
            runtime=context;Released=Emerging=false;elapsed=0;
            station.DoorOpened-=TryRelease;station.DoorOpened+=TryRelease;
            cart.gameObject.SetActive(false);
        }
        public void TryRelease()
        {
            var player=runtime.SceneFlow!=null?runtime.SceneFlow.PlayerBody:null;
            if(Released||player==null||runtime.GameplayMode!=null&&!runtime.GameplayMode.AllowsMovement||station.visual.forceRenderingOff||!station.enabled||Vector2.Distance(player.position,door.position)>6)return;
            Released=Emerging=true;elapsed=0;station.HoldDoorOpen=true;cart.transform.position=door.position;cart.gameObject.SetActive(true);cart.SetOperational(false);
            foreach(var collider in cart.GetComponentsInChildren<Collider2D>(true))collider.enabled=false;
            cart.UpdateBeamMemory(true,Time.time);
        }
        private void Update()=>Advance(Time.deltaTime);
        public void Advance(float seconds)
        {
            if(!Emerging||runtime.GameplayMode!=null&&!runtime.GameplayMode.AllowsMovement||station.visual.forceRenderingOff)return;
            elapsed+=Mathf.Max(0,seconds);cart.transform.position=Vector2.Lerp(door.position,exit.position,Mathf.Clamp01(elapsed/emergenceSeconds));cart.UpdateBeamMemory(true,Time.time);
            if(elapsed<emergenceSeconds)return;
            Emerging=false;station.HoldDoorOpen=false;
            foreach(var collider in cart.GetComponentsInChildren<Collider2D>(true))collider.enabled=true;
            cart.SetOperational(true,false,.6f);Physics2D.SyncTransforms();
        }
        private void OnDisable(){if(station!=null){station.DoorOpened-=TryRelease;station.HoldDoorOpen=false;}}
    }
}
