using System.Collections.Generic;
using UnityEngine;

namespace Courier
{
    // One reverse shortest-path tree per destination. A field destination
    // splits the road at a virtual junction so either approach can win.
    public sealed class Itinerary
    {
        public const int Point=-2, None=-1;
        readonly float[] cost = new float[Basin.Nodes.Length];
        readonly Road[] exit = new Road[Basin.Nodes.Length];
        readonly bool[] seen = new bool[Basin.Nodes.Length];
        public readonly List<Vector2> path = new();
        public int destination { get; private set; } = None;
        public bool direct { get; private set; }
        public float distance { get; private set; }
        public string instruction { get; private set; } = "";
        public Vector2 heading { get; private set; }
        public Vector2 goal { get; private set; }
        Road last;
        float end,spur;
        int cut;

        float Weight(Road road) => direct ? 1 : road.kind==0 ? 1 : road.kind==1 ? 1.32f : 2.35f;
        float FinalLength(int node)=>node==last.from?end:last.Length-end;

        public void Plan(int target,bool shortest,Vector2 waypoint=default)
        {
            path.Clear();
            destination=target;
            direct=shortest;
            distance=0;
            instruction="";
            last=null;
            if(target==None) return;
            for(int i=0;i<cost.Length;i++)
            {
                cost[i]=float.PositiveInfinity;
                exit[i]=null;
                seen[i]=false;
            }
            if(target==Point)
            {
                goal=waypoint;
                var hit=Basin.Nearest(goal);
                last=hit.road;
                cut=hit.index;
                spur=hit.distance;
                end=Mathf.Lerp(last.metres[cut-1],last.metres[cut],hit.t);
                cost[last.from]=end*Weight(last);
                cost[last.to]=(last.Length-end)*Weight(last);
            }
            else
            {
                cost[target]=0;
                goal=Basin.XZ(Basin.Nodes[target]);
            }
            for(int n=0;n<cost.Length;n++)
            {
                int current=-1;
                for(int i=0;i<cost.Length;i++)
                    if(!seen[i] && (current<0 || cost[i]<cost[current])) current=i;
                seen[current]=true;
                foreach(var r in Basin.Roads)
                {
                    if(current!=r.from && current!=r.to) continue;
                    int other=r.Other(current);
                    float next=cost[current]+Weight(r)*r.Length;
                    if(next>=cost[other]) continue;
                    cost[other]=next;
                    exit[other]=r;
                }
            }
        }

        public Road FirstExit(int node) => exit[node];

        // A town beyond a junction may be closer by heading straight back.
        // Prefer a destination served by this exit. On minor cut-throughs
        // without one, still require an onward route at the far end.
        public static int Signpost(Itinerary[] plans,int node,Road via)
        {
            int next=via.Other(node), town=None;
            float best=float.PositiveInfinity;
            bool preferred=false;
            foreach(var plan in plans)
            {
                if(plan.FirstExit(next)==via) continue;
                bool match=plan.FirstExit(node)==via;
                if(preferred && !match) continue;
                float length=plan.Between(next);
                if(match==preferred && length>=best) continue;
                best=length;
                town=plan.destination;
                preferred=match;
            }
            return town;
        }

        public float Between(int origin)
        {
            if(destination==None) return float.PositiveInfinity;
            int node=origin;
            float length=0;
            while(node!=destination)
            {
                var road=exit[node];
                if(road==null) return last==null?float.PositiveInfinity:length+FinalLength(node)+spur;
                node=road.Other(node);
                length+=road.Length;
            }
            return length;
        }

        public static string Range(float m) => m<1000 ? $"{m:0} m" : $"{m/1000:0.0} km";

        void Trace(Road road,int start,bool forward,bool finish=false)
        {
            int stop=finish?cut:road.points.Length;
            if(forward)
            {
                for(int i=start;i<stop;i++)
                    if((road.points[i]-path[^1]).sqrMagnitude>=64) path.Add(road.points[i]);
            }
            else
            {
                stop=finish?cut:0;
                for(int i=start;i>=stop;i--)
                    if((road.points[i]-path[^1]).sqrMagnitude>=64) path.Add(road.points[i]);
            }
            var p=finish?road.At(end):forward?road.points[^1]:road.points[0];
            if(path[^1]!=p) path.Add(p);
            if(finish && path[^1]!=goal) path.Add(goal);
        }

        public void Follow(Vector2 p)
        {
            if(destination==None) return;
            path.Clear();
            path.Add(p);
            float gap=Vector2.Distance(p,goal);
            if(gap<(last!=null?Mathf.Max(32,spur+8):32))
            {
                path.Add(goal);
                distance=gap;
                heading=goal-p;
                instruction=last==null?"at stop":"off road  /  "+Range(gap);
                return;
            }
            var (road,index,t,offset)=Basin.Nearest(p);
            float progress=Mathf.Lerp(road.metres[index-1],road.metres[index],t);
            bool forward=road==last?progress<=end:
                cost[road.to]+(road.Length-progress)*Weight(road)<=cost[road.from]+progress*Weight(road);
            int node=forward?road.to:road.from;
            distance=offset+(road==last?Mathf.Abs(end-progress)+spur:forward?road.Length-progress:progress);
            path.Add(road.At(progress));
            Trace(road,forward?index:index-1,forward,road==last);
            instruction=offset>20 ? "rejoin  "+road.code.ToLowerInvariant() : "";
            while(node!=destination && road!=last)
            {
                var next=exit[node]??last;
                if(next==null) break;
                var origin=Basin.XZ(Basin.Nodes[node]);
                Vector2 Out(Road r) => (r.At(r.from==node?24:r.Length-24)-origin).normalized;
                float angle=Vector2.SignedAngle(-Out(road),Out(next));
                if(instruction=="" && (Mathf.Abs(angle)>28 || road.code!=next.code))
                {
                    string dir=Mathf.Abs(angle)<28 ? "ahead" : angle>0 ? "left" : "right";
                    instruction=$"{dir}  {next.code.ToLowerInvariant()}  /  {Range(distance)}";
                }
                Trace(next,next.from==node?1:next.points.Length-2,next.from==node,next==last);
                distance+=next==last?FinalLength(node)+spur:next.Length;
                node=next.Other(node);
                road=next;
            }
            if(instruction=="") instruction=road.code.ToLowerInvariant()+(last==null?"  /  keep ahead":"  /  field approach");
            heading=goal-p;
            foreach(var point in path)
                if((point-p).sqrMagnitude>25*25) { heading=point-p; break; }
        }
    }
}
