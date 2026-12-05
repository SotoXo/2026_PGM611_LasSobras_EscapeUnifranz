using System.Collections.Generic;
using EscapeUNIFRANZ.Core;
using EscapeUNIFRANZ.Encounters;
using EscapeUNIFRANZ.Hazards;
using EscapeUNIFRANZ.Narrative;
using UnityEngine;
namespace EscapeUNIFRANZ.World
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CraftedMine : MonoBehaviour
    {
        public SpriteRenderer visual;public Sprite[] frames;public float[] durations;
        private GameplayModeController mode;private float age,clock,nextProbe;private int frame;private bool exploded;
        private Collider2D sensor;
        private readonly Collider2D[] contacts=new Collider2D[32];
        private readonly Collider2D[] blastHits=new Collider2D[64];
        private readonly HashSet<int> damaged=new HashSet<int>();
        private readonly List<RaycastHit2D> sightHits=new List<RaycastHit2D>(16);
        public bool Exploded=>exploded;
        private void Awake(){var body=GetComponent<Rigidbody2D>();if(body==null)body=gameObject.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Dynamic;body.gravityScale=0;body.constraints=RigidbodyConstraints2D.FreezeAll;body.sleepMode=RigidbodySleepMode2D.NeverSleep;sensor=GetComponent<Collider2D>();if(sensor!=null)sensor.isTrigger=true;}
        public void Bind(GameplayModeController value)=>mode=value;
        private void Update()=>Advance(Time.deltaTime);
        public void Advance(float seconds)
        {
            if(mode!=null&&!mode.AllowsMovement)return;
            age+=Mathf.Max(0,seconds);
            if(!exploded)
            {
                if(age>=1f&&age>=nextProbe){nextProbe=age+.1f;ProbeContacts();}
                if(!exploded){if(visual!=null&&frames!=null&&frames.Length>3)visual.sprite=frames[(int)(age*5)%4];return;}
            }
            // A newly triggered explosion keeps its first frame for a full duration.
            else clock+=Mathf.Max(0,seconds);
            while(clock>=durations[frame]){clock-=durations[frame];if(++frame>=frames.Length){Destroy(gameObject);return;}visual.sprite=frames[frame];}
        }
        private void ProbeContacts()
        {
            if(sensor==null)sensor=GetComponent<Collider2D>();if(sensor==null||!sensor.enabled)return;
            var filter=ContactFilter2D.noFilter;filter.useTriggers=false;
            int count=sensor.Overlap(filter,contacts);
            for(int i=0;i<count&&!exploded;i++)TryDetonate(contacts[i]);
        }
        private void OnTriggerStay2D(Collider2D other)=>TryDetonate(other);
        private void OnTriggerEnter2D(Collider2D other)=>TryDetonate(other);
        public bool TryDetonate(Collider2D other)
        {
            if(exploded||age<1f||(mode!=null&&!mode.AllowsMovement)||other==null||other.isTrigger)return false;
            var crab=other.GetComponentInParent<MechanicalCrabController>();var robot=other.GetComponentInParent<MiniAutoController>();
            if(crab==null&&robot==null)return false;
            exploded=true;frame=4;clock=0;visual.sortingLayerName="Effects";visual.sprite=frames[frame];GetComponent<Collider2D>().enabled=false;
            // Contact already proves that this robot stepped on the mine. Its
            // art pivot or another robot must not hide it from its own blast.
            Transform stepped=crab!=null?crab.transform:robot.transform;damaged.Add(stepped.GetInstanceID());
            var filter=ContactFilter2D.noFilter;filter.useTriggers=false;
            int count=Physics2D.OverlapCircle(transform.position,1.25f,filter,blastHits);
            if(crab!=null)crab.ReceiveMineHit();else robot.ReceiveMineHit();
            for(int i=0;i<count;i++)
            {
                var hit=blastHits[i];if(hit==null)continue;
                var c=hit.GetComponentInParent<MechanicalCrabController>();var r=hit.GetComponentInParent<MiniAutoController>();
                Transform target=c!=null?c.transform:r!=null?r.transform:null;
                if(target==null||!damaged.Add(target.GetInstanceID())||!DetectionSensor2D.HasLineOfSight(transform.position,hit.ClosestPoint(transform.position),~0,transform,target,sightHits))continue;
                if(c!=null)c.ReceiveMineHit();else r.ReceiveMineHit();
            }
            ProjectAudioHooks.EmitAt(AudioCue.DistantImpact,transform.position);return true;
        }
    }
}
