using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Narrative;
using EscapeUNIFRANZ.World;
using System.Collections.Generic;
using UnityEngine;
namespace EscapeUNIFRANZ.Hazards
{
    [RequireComponent(typeof(MiniAutoController))]
    public sealed class YellowAutoExplosion : MonoBehaviour, IZoneRuntimeInitializable
    {
        public float activationDistance=.85f;
        public float damageRadius=1.5f;
        public int damage=4;
        public float armingSeconds=1f;
        public Material explosionMaterial;
        public bool Exploded { get; private set; }
        public bool IsArming {get;private set;}
        private ZoneRuntimeContext runtime;
        private MiniAutoController cart;
        private YellowAutoExplosionEffect effect;
        private PatrolMover2D mover;
        private readonly Dictionary<Renderer,bool> hiddenBody=new Dictionary<Renderer,bool>();
        private float armingElapsed;
        public void Initialize(ZoneRuntimeContext context)
        {
            runtime=context;cart=GetComponent<MiniAutoController>();
            mover=GetComponent<PatrolMover2D>();
            foreach(var contact in GetComponentsInChildren<HazardContact2D>(true))contact.enabled=false;
        }
        private void Update()=>Advance(Time.deltaTime);
        public bool TryDetonate()=>Advance(0);
        public bool Advance(float elapsed)
        {
            var body=runtime.SceneFlow!=null?runtime.SceneFlow.PlayerBody:null;
            if(Exploded||cart==null||cart.directionalArt==null||body==null||runtime.Session==null||runtime.GameplayMode!=null&&!runtime.GameplayMode.AllowsMovement)return false;
            if(!IsArming)
            {
                if(!cart.CanBeStunned||Vector2.Distance(body.position,transform.position)>activationDistance||!DetectionSensor2D.HasLineOfSight(transform.position,body.position,~0,transform,body.transform))return false;
                var facing=mover.Facing;int index=Mathf.Abs(facing.x)>Mathf.Abs(facing.y)?(facing.x>0?0:1):(facing.y>0?3:2);var direction=cart.directionalArt.directions[index];
                var obj=new GameObject("Explosion_Auto_Amarillo");obj.transform.SetParent(runtime.Zone.transform,false);obj.transform.position=transform.position;
                var visual=obj.AddComponent<SpriteRenderer>();visual.sortingLayerName="Effects";
                effect=obj.AddComponent<YellowAutoExplosionEffect>();effect.Bind(visual,direction.explosion,direction.explosionSeconds,runtime.GameplayMode,true,explosionMaterial);
                foreach(var renderer in GetComponentsInChildren<Renderer>(true)){hiddenBody[renderer]=renderer.enabled;renderer.enabled=false;}
                mover.MovementLocked=true;GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;
                IsArming=true;armingElapsed=0;return false;
            }
            if(cart.State==MobileThreatState.Disabled||cart.HitsRemaining<=0){CancelArming();return false;}
            armingElapsed+=Mathf.Max(0,elapsed);if(armingElapsed<armingSeconds)return false;
            IsArming=false;Exploded=true;mover.MovementLocked=false;effect.PlayExplosion();effect=null;
            if(Vector2.Distance(body.position,transform.position)<=damageRadius)runtime.Session.RequestExplosionDamage(damage,"La explosión del auto amarillo te alcanzó.");
            ProjectAudioHooks.EmitAt(AudioCue.DistantImpact,transform.position);cart.ReceiveMineHit();return true;
        }
        private void CancelArming()
        {
            IsArming=false;armingElapsed=0;
            if(effect!=null){if(Application.isPlaying)Destroy(effect.gameObject);else DestroyImmediate(effect.gameObject);effect=null;}
            if(mover!=null)mover.MovementLocked=false;
            foreach(var pair in hiddenBody)if(pair.Key!=null)pair.Key.enabled=pair.Value;hiddenBody.Clear();
        }
        private void OnDisable(){if(IsArming)CancelArming();}
    }
}
