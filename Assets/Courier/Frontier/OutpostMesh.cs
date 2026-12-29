using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Courier.Enamel;

namespace Courier
{
    // Geometry is authored in metres facing -Z. Each local frame can be placed along
    // either street frontage. Only moving pieces and physical volumes need objects.
    internal sealed partial class Yard
    {
        readonly OutpostLife life;
        readonly Transform root;
        readonly List<Vector3> points=new();
        readonly List<Vector2> uvs=new();
        readonly List<int> dull=new(), bright=new();
        Vector3 origin;
        Quaternion orientation=Quaternion.identity;

        internal Yard(OutpostLife life,Transform parent,string name,Vector3 local,Quaternion rotation)
        {
            this.life=life;
            root=Child(name,local,rotation,parent);
        }

        static Transform Child(string name,Vector3 local,Quaternion rotation,Transform parent)
        {
            var result=new GameObject(name).transform;
            result.SetParent(parent,false);
            result.SetLocalPositionAndRotation(local,rotation);
            return result;
        }

        internal void Finish()
        {
            if(points.Count==0) return;
            var mesh=new Mesh { name=root.name, hideFlags=HideFlags.DontSave };
            if(points.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetUVs(0,uvs);
            mesh.subMeshCount=dull.Count!=0 && bright.Count!=0 ? 2 : 1;
            if(dull.Count!=0) mesh.SetTriangles(dull,0,false);
            if(bright.Count!=0) mesh.SetTriangles(bright,mesh.subMeshCount-1,false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=life.Materials(mesh,dull.Count!=0,bright.Count!=0);
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        static Vector3 V(float x,float y,float z) => new(x,y,z);
        Vector3 At(Vector3 p) => origin+orientation*p;

        readonly struct Frame : IDisposable
        {
            readonly Yard yard;
            readonly Vector3 origin;
            readonly Quaternion orientation;
            internal Frame(Yard yard,Vector3 p,Quaternion q)
            {
                this.yard=yard;
                origin=yard.origin;
                orientation=yard.orientation;
                yard.origin=yard.At(p);
                yard.orientation*=q;
            }
            public void Dispose() => (yard.origin,yard.orientation)=(origin,orientation);
        }

        Frame Place(float x,float z,float yaw=0,float y=0)
            => new(this,V(x,y,z),Quaternion.Euler(0,yaw,0));
        Frame Tilt(Vector3 p,float pitch,float yaw,float roll)
            => new(this,p,Quaternion.Euler(pitch,yaw,roll));

        Transform Joint(string name,Vector3 pivot,Action<Yard> build)
        {
            var part=new Yard(life,root,name,At(pivot),orientation);
            build(part);
            part.Finish();
            return part.root;
        }

        void Motor(string name,Vector3 pivot,Vector3 axis,float rate,Action<Yard> build,bool radio=false)
        {
            if(rate!=0) life.Motor(Joint(name,pivot,build),axis,rate,radio);
            else using(new Frame(this,pivot,Quaternion.identity)) build(this);
        }

        void Reveal(string name,Predicate<Waybill> show,Action<Yard> build,bool initially=false)
            => life.Reveal(Joint(name,Vector3.zero,build),show,initially);

        void LightAt(float x,float y,float z,float range=12,float power=6)
            => life.Lamp(root,At(V(x,y,z)),range,power,new Color(1,.64f,.34f));

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Rect uv,bool lit)
        {
            int i=points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            uvs.Add(uv.min); uvs.Add(new Vector2(uv.xMin,uv.yMax));
            uvs.Add(uv.max); uvs.Add(new Vector2(uv.xMax,uv.yMin));
            var indices=lit?bright:dull;
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }

        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector2 uv,bool lit)
        {
            var indices=lit?bright:dull;
            int i=points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            uvs.Add(uv); uvs.Add(uv); uvs.Add(uv);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }

        // Merge axis-aligned hit boxes at site level. Avoid colliders on trim,
        // painted lines and signs so loose freight cannot snag on tiny details.
        void Solid(float x,float y,float z,float w,float h,float d)
        {
            var p=At(V(x,y,z));
            var size=V(w,h,d);
            Vector3 local=orientation*size;
            var absolute=V(Mathf.Abs(local.x),Mathf.Abs(local.y),Mathf.Abs(local.z));
            bool aligned=Mathf.Abs(absolute.x*absolute.y*absolute.z-w*h*d)<.0001f*w*h*d &&
                Mathf.Abs(Vector3.Dot(orientation*Vector3.up,Vector3.up))>.99999f &&
                Mathf.Abs((orientation*Vector3.forward).x*(orientation*Vector3.forward).z)<.0001f;
            var node=aligned?root:Child("Structure",p,orientation,root);
            var collider=node.gameObject.AddComponent<BoxCollider>();
            collider.center=aligned?p:Vector3.zero;
            collider.size=aligned?absolute:size;
        }

        void Box(Enamel color,float x,float y,float z,float w,float h,float d,bool solid=false,bool lit=false)
        {
            var r=orientation*V(w*.5f,0,0);
            var u=orientation*V(0,h*.5f,0);
            var f=orientation*V(0,0,d*.5f);
            var a=At(V(x,y,z))-r-u-f;
            r*=2; u*=2; f*=2;
            var uv=new Rect(life.UV(color),Vector2.zero);
            Quad(a,a+u,a+u+r,a+r,uv,lit);
            Quad(a+r+f,a+r+f+u,a+u+f,a+f,uv,lit);
            Quad(a+f,a+u+f,a+u,a,uv,lit);
            Quad(a+r,a+r+u,a+r+u+f,a+r+f,uv,lit);
            Quad(a+u,a+u+f,a+u+r+f,a+u+r,uv,lit);
            Quad(a+f,a,a+r,a+r+f,uv,lit);
            if(solid) Solid(x,y,z,w,h,d);
        }

        void Glow(Enamel color,float x,float y,float z,float w,float h,float d)
            => Box(color,x,y,z,w,h,d,false,true);

        void Beam(Enamel color,Vector3 a,Vector3 b,float width,float height=0,bool solid=false)
        {
            var delta=b-a;
            var up=Mathf.Abs(delta.normalized.y)>.9999f ? Vector3.right : Vector3.up;
            using(new Frame(this,(a+b)*.5f,Quaternion.LookRotation(delta,up)))
                Box(color,0,0,0,width,height==0?width:height,delta.magnitude,solid);
        }

        // Flat-shaded cylinder, cone or frustum with optional glow.
        void Drum(Enamel color,float x,float y,float z,float radius,float height,
            int sides=10,float top=-1,bool lit=false)
        {
            if(top<0) top=radius;
            var center=At(V(x,y-height*.5f,z));
            var cap=At(V(x,y+height*.5f,z));
            var uv=life.UV(color);
            var rect=new Rect(uv,Vector2.zero);
            var last=orientation*Vector3.forward;
            for(int i=1;i<=sides;i++)
            {
                float angle=2*Mathf.PI*i/sides;
                var next=orientation*V(Mathf.Sin(angle),0,Mathf.Cos(angle));
                var a=center+last*radius;
                var b=center+next*radius;
                var c=cap+next*top;
                var d=cap+last*top;
                Tri(center,b,a,uv,lit);
                if(top>0)
                {
                    Quad(a,b,c,d,rect,lit);
                    Tri(cap,d,c,uv,lit);
                }
                else Tri(a,b,cap,uv,lit);
                last=next;
            }
        }

        void Pipe(Enamel color,Vector3 a,Vector3 b,float r,int sides=8)
        {
            using(new Frame(this,(a+b)*.5f,Quaternion.FromToRotation(Vector3.up,b-a)))
                Drum(color,0,0,0,r,(b-a).magnitude,sides);
        }

        void Cable(Vector3 a,Vector3 b,float drop,float width=.045f)
        {
            Vector3 p=a;
            for(int i=1;i<=8;i++)
            {
                float t=i/8f;
                var q=Vector3.Lerp(a,b,t)-Vector3.up*(4*drop*t*(1-t));
                Beam(Rubber,p,q,width);
                p=q;
            }
        }

        void Letter(string name,Enamel bg,Enamel ink,float x,float y,float z,
            float w,float h,bool lit=false)
        {
            var a=At(V(x-w*.5f,y-h*.5f,z));
            var right=orientation*V(w,0,0);
            var up=orientation*V(0,h,0);
            Quad(a,a+up,a+up+right,a+right,life.Label(name,bg,ink),lit);
        }

        void Sign(string label,float x,float y,float z,float w,float h,
            Enamel bg=Teal,Enamel ink=Paper,bool lit=true)
        {
            Box(Tar,x,y,z,w+.13f,h+.13f,.12f);
            Letter(label,bg,ink,x,y,z-.07f,w,h,lit);
        }
    }
}
