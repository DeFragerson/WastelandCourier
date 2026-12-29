using UnityEngine;

namespace Courier
{
    // One webbing sling. Its two legs run from opposite bed rails to the
    // upper corners of the chosen case. Only tension is transmitted, never
    // compression. The case and the vehicle remain independent rigidbodies.
    public sealed partial class Career
    {
        readonly Transform[] tapes=new Transform[3];
        readonly Vector3[] onBox=new Vector3[2], onBed=new Vector3[2];
        readonly float[] lengths=new float[2];
        Rigidbody strapped;

        void BindCase(int index)
        {
            strapped=Game.crates[index];
            var shape=strapped.GetComponent<BoxCollider>();
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;
                var worldEdge=Truck.transform.right*side;
                var right=strapped.transform.right;
                var forward=strapped.transform.forward;
                Vector3 direction=Mathf.Abs(Vector3.Dot(worldEdge,right))>Mathf.Abs(Vector3.Dot(worldEdge,forward))
                    ? Vector3.right*Mathf.Sign(Vector3.Dot(worldEdge,right))
                    : Vector3.forward*Mathf.Sign(Vector3.Dot(worldEdge,forward));
                onBox[i]=shape.center+Vector3.Scale(shape.size,(direction+Vector3.up)*.52f);
                var grip=strapped.transform.TransformPoint(onBox[i]);
                float z=Mathf.Clamp(Truck.transform.InverseTransformPoint(grip).z,-3.55f,-.52f);
                onBed[i]=new Vector3(1.10f*side,1.42f,z);
                lengths[i]=Vector3.Distance(grip,Truck.transform.TransformPoint(onBed[i]));
            }
            Data.belt=index;
            for(int i=0;i<tapes.Length;i++)
            {
                if(!tapes[i]) tapes[i]=NewLine("Amber webbing",PrimitiveType.Cube);
                tapes[i].gameObject.SetActive(true);
            }
            DrawTape();
        }

        void Unclip()
        {
            if(!strapped) return;
            foreach(var part in tapes) part.gameObject.SetActive(false);
            strapped=null;
            Data.belt=-1;
        }

        internal bool Ratchet(int index)
        {
            if(!Data.Own(Tie) || !Stopped || Foot.Hands.Holding) return Deny("stop with empty hands first");
            if(index==Data.belt)
            {
                Unclip();
                Notify("tie-down released","accept");
            }
            else
            {
                if(Data.load==null || index<0 || index>=Data.load.count || !AboardNow(index)) return Deny("load this case first");
                var box=Game.crates[index];
                if(Vector3.Dot(box.transform.up,Truck.transform.up)<.72f) return Deny("stand the case upright first");
                BindCase(index);
                Notify("case B-"+(index+1)+" secured","accept");
            }
            Save();
            return true;
        }

        internal bool AboardNow(int index)
        {
            var box=Game.crates[index];
            return box.gameObject.activeSelf && !Foot.Hands.IsHolding(box) &&
                   BedResistance.Contains(Truck.transform.InverseTransformPoint(box.worldCenterOfMass));
        }

        void Tension()
        {
            if(!strapped) return;
            if(!AboardNow(Data.belt)) { Unclip(); return; }
            for(int i=0;i<2;i++)
            {
                var a=Truck.transform.TransformPoint(onBed[i]);
                var b=strapped.transform.TransformPoint(onBox[i]);
                var dir=(a-b).normalized;
                float extension=Vector3.Distance(a,b)-lengths[i];
                if(extension>.62f)
                {
                    Unclip();
                    Notify("strap slipped   /   check your load","warning");
                    return;
                }
                float stretch=Vector3.Dot(Truck.GetPointVelocity(a)-strapped.GetPointVelocity(b),dir);
                float force=Mathf.Clamp((extension+.012f)*155+stretch*7.5f,0,24)*strapped.mass;
                strapped.AddForceAtPosition(dir*force,b);
                if(!Foot.Walking) Truck.AddForceAtPosition(-dir*force,a);
            }
        }

        void DrawTape()
        {
            if(!strapped) return;
            void Span(int index,Vector3 a,Vector3 b)
            {
                var t=tapes[index];
                Vector3 delta=b-a;
                t.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(Vector3.ProjectOnPlane(Truck.transform.forward,delta),delta));
                t.localScale=new Vector3(.026f,delta.magnitude+.02f,.092f);
            }
            Vector3 a=strapped.transform.TransformPoint(onBox[0]);
            Vector3 b=strapped.transform.TransformPoint(onBox[1]);
            Span(0,Truck.transform.TransformPoint(onBed[0]),a);
            Span(1,a,b);
            Span(2,b,Truck.transform.TransformPoint(onBed[1]));
        }
    }
}
