using System.Collections.Generic;
using UnityEngine;
namespace EscapeUNIFRANZ.Hazards
{
    // Incremental A*: several alerted robots cannot flood one frame with grid queries.
    internal sealed class ObstacleRoute2D
    {
        const int Width=121,Center=Width/2,Count=Width*Width;
        public const int ExpansionBudget=16;
        const int SharedFrameBudget=128,SearchLimit=4096;
        static int budgetFrame=-1,frameRemaining;
        readonly int[] parent=new int[Count],cost=new int[Count],heap=new int[Count],heapIndex=new int[Count];
        readonly float[] priority=new float[Count];
        readonly byte[] status=new byte[Count],occupancy=new byte[Count];
        readonly Collider2D[] overlaps=new Collider2D[32];
        readonly RaycastHit2D[] hits=new RaycastHit2D[32];
        readonly List<Vector2> route=new List<Vector2>(128);
        Transform owner,target;
        bool cart,planning;
        Vector2 size,origin,plannedGoal,gridGoal;
        float spacing,nextPlanAt;
        ContactFilter2D filter;
        int cursor,heapCount,expanded,searchFrame=-1;
        public int LastExpansionCount{get;private set;}
        public int LastQueryCount{get;private set;}
        public bool Planning=>planning;
        public void Clear(){route.Clear();cursor=0;planning=false;nextPlanAt=0;}
        public Vector2 Next(Vector2 start,Vector2 goal,Vector2 footprint,Transform unit,Transform ignoredTarget,float cell,float now)
        {
            LastExpansionCount=LastQueryCount=0;
            if(owner!=unit||target!=ignoredTarget||size!=footprint)
            {Clear();if(owner!=unit)cart=unit.GetComponent<MiniAutoController>()!=null;}
            owner=unit;target=ignoredTarget;size=footprint;
            filter=ContactFilter2D.noFilter;filter.useTriggers=false;
            if(ClearSegment(start,goal)){route.Clear();cursor=0;planning=false;return goal;}
            bool changed=(goal-plannedGoal).sqrMagnitude>cell*cell;
            if(now>=nextPlanAt&&((!planning&&cursor>=route.Count)||changed))
            {
                plannedGoal=goal;nextPlanAt=now+.6f;
                if(!Free(goal)){route.Clear();cursor=0;planning=false;return start;}
                Begin(start,goal,cell);
            }
            if(planning)
            {
                int budget=ExpansionBudget;
                if(Application.isPlaying)
                {
                    int frame=Time.frameCount;
                    if(budgetFrame!=frame){budgetFrame=frame;frameRemaining=SharedFrameBudget;}
                    budget=searchFrame==frame?0:Mathf.Min(budget,frameRemaining);searchFrame=frame;
                }
                Step(budget,now);
                if(Application.isPlaying)frameRemaining-=LastExpansionCount;
            }
            while(cursor<route.Count&&(route[cursor]-start).sqrMagnitude<cell*cell*.16f)cursor++;
            if(cursor>=route.Count)return start;
            if(!ClearSegment(start,route[cursor])){route.Clear();cursor=0;planning=false;return start;}
            return route[cursor];
        }
        bool Ignore(Transform hit)=>hit.IsChildOf(owner)||(target!=null&&hit.IsChildOf(target))||cart&&hit.GetComponent<EscapeUNIFRANZ.World.MetalFactoryDoor>()!=null;
        bool ClearSegment(Vector2 from,Vector2 to)
        {
            LastQueryCount++;Vector2 delta=to-from;
            int count=Physics2D.BoxCast(from,size,0,delta.normalized,filter,hits,delta.magnitude);
            if(count==hits.Length)return false;
            for(int i=0;i<count;i++)if(hits[i].collider!=null&&!Ignore(hits[i].transform))return false;
            return true;
        }
        bool Free(Vector2 point)
        {
            LastQueryCount++;int count=Physics2D.OverlapBox(point,size,0,filter,overlaps);
            if(count==overlaps.Length)return false;
            for(int i=0;i<count;i++)if(overlaps[i]!=null&&!Ignore(overlaps[i].transform))return false;
            return true;
        }
        Vector2 Point(int index)=>origin+new Vector2(index%Width-Center,index/Width-Center)*spacing;
        void Begin(Vector2 start,Vector2 goal,float cell)
        {
            route.Clear();cursor=0;origin=start;spacing=Mathf.Max(.05f,cell);gridGoal=(goal-start)/spacing+Vector2.one*Center;
            heapCount=expanded=0;planning=true;
            for(int i=0;i<Count;i++){parent[i]=-1;cost[i]=int.MaxValue;heapIndex[i]=-1;status[i]=occupancy[i]=0;}
            int first=Center*Width+Center;cost[first]=0;occupancy[first]=1;Push(first);
        }
        void Step(int budget,float now)
        {
            int first=Center*Width+Center;
            while(planning&&heapCount>0&&LastExpansionCount<budget&&expanded<SearchLimit)
            {
                int index=Pop(),x=index%Width,y=index/Width;status[index]=2;expanded++;LastExpansionCount++;
                Vector2 point=Point(index);
                if((point-plannedGoal).sqrMagnitude<=spacing*spacing*2&&ClearSegment(point,plannedGoal))
                {
                    for(int n=index;n!=first;n=parent[n])route.Add(Point(n));
                    route.Reverse();route.Add(plannedGoal);planning=false;return;
                }
                for(int d=0;d<4;d++)
                {
                    int nx=x+(d==0?1:d==1?-1:0),ny=y+(d==2?1:d==3?-1:0);
                    if(nx<0||ny<0||nx>=Width||ny>=Width)continue;
                    int next=ny*Width+nx;if(status[next]==2||cost[index]+1>=cost[next])continue;
                    Vector2 candidate=Point(next);
                    if(occupancy[next]==0)occupancy[next]=(byte)(Free(candidate)?1:2);
                    if(occupancy[next]==2||!ClearSegment(point,candidate))continue;
                    parent[next]=index;cost[next]=cost[index]+1;Push(next);
                }
            }
            if(heapCount==0||expanded>=SearchLimit){planning=false;nextPlanAt=now+1.5f;}
        }
        void Push(int index)
        {
            float dx=Mathf.Abs(index%Width-gridGoal.x),dy=Mathf.Abs(index/Width-gridGoal.y);
            priority[index]=cost[index]+dx+dy+(dx*dx+dy*dy)*.00001f;
            int at=heapIndex[index];
            if(at<0){at=heapCount++;heap[at]=index;heapIndex[index]=at;status[index]=1;}
            while(at>0){int parentAt=(at-1)/2;if(priority[heap[parentAt]]<=priority[index])break;Swap(at,parentAt);at=parentAt;}
        }
        int Pop()
        {
            int result=heap[0];heapIndex[result]=-1;heapCount--;
            if(heapCount==0)return result;
            heap[0]=heap[heapCount];heapIndex[heap[0]]=0;int at=0;
            while(true)
            {
                int child=at*2+1;if(child>=heapCount)break;
                if(child+1<heapCount&&priority[heap[child+1]]<priority[heap[child]])child++;
                if(priority[heap[at]]<=priority[heap[child]])break;
                Swap(at,child);at=child;
            }
            return result;
        }
        void Swap(int a,int b){int value=heap[a];heap[a]=heap[b];heap[b]=value;heapIndex[heap[a]]=a;heapIndex[heap[b]]=b;}
    }
}
