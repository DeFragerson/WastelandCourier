using UnityEngine;
using static UnityEngine.Mathf;

namespace Courier
{
    // Rooks turn over the old junctions. One small dynamic mesh per flock,
    // with no individual actors, colliders or work outside the camera frustum.
    sealed class LandscapeBirds : MonoBehaviour
    {
        Mesh mesh;
        MeshRenderer flock;
        Vector3[] vertices;
        int cursor;
        float phase;

        public static void Nest(LandscapeAssets assets)
        {
            var matte=assets.Matte("Rook feathers",Texture2D.whiteTexture,new Vector4(5,.03f,.005f,.01f));
            matte.SetColor("_BaseColor",new Color32(49,46,50,255));
            foreach(int i in new[]{10,11,13,14,17,18,21,22,24,26,28,29,31,32,35})
            {
                var shape=assets.Own(new Mesh{name="Rooks"});
                shape.MarkDynamic();
                var obj=assets.Render("Rookery",shape,matte,false);
                obj.transform.localPosition=Basin.Nodes[i]+Vector3.up*(24+i%7);
                var birds=obj.AddComponent<LandscapeBirds>();
                birds.mesh=shape;
                birds.phase=i*2.81f;
                birds.flock=obj.GetComponent<MeshRenderer>();
                birds.vertices=new Vector3[(5+i%4)*60];
                birds.Fly(0);
                var indices=new int[birds.vertices.Length];
                for(int j=0;j<indices.Length;j++) indices[j]=j;
                shape.SetTriangles(indices,0);
                shape.bounds=new Bounds(Vector3.zero,new Vector3(108,18,108));
                shape.RecalculateNormals();
            }
        }

        void Feather(Vector3 a,Vector3 b,Vector3 c)
        {
            vertices[cursor++]=a; vertices[cursor++]=b; vertices[cursor++]=c;
            vertices[cursor++]=a; vertices[cursor++]=c; vertices[cursor++]=b;
        }

        void Fly(float time)
        {
            cursor=0;
            for(int i=0;cursor<vertices.Length;i++)
            {
                float a=phase+time*.21f-i*.16f;
                var outwards=new Vector3(Sin(a),0,Cos(a));
                var f=new Vector3(Cos(a),0,-Sin(a));
                var up=Vector3.up;
                var p=outwards*(39+8*Sin(i*1.82f+phase)+4*Cos(a*2))+up*(3*Sin(a+i)+2*Sin(phase+time*.63f));
                float beat=time*14.1f+i*1.92f;
                float flap=Sin(beat)*Clamp01(.45f+Cos(time*1.21f+i*.67f));
                for(int s=-1;s<=1;s+=2)
                {
                    var side=(outwards+up*.23f)*s;
                    var nose=p+f*.48f;
                    var root=p+side*.16f;
                    var tail=p-f*.71f+side*.18f;
                    Feather(nose,root,p-f*.49f);
                    Feather(p-f*.28f,tail,p-f*.75f);
                    var elbow=p+side*.63f+up*(.11f+flap*.26f);
                    var bend=elbow-f*.32f;
                    var tip=p+side*(1.15f-.12f*flap*flap)-f*.25f+up*(.14f+.67f*flap);
                    Feather(root+f*.13f,elbow,bend);
                    Feather(root+f*.13f,bend,p-f*.29f);
                    Feather(elbow,tip,bend);
                }
            }
            mesh.SetVertices(vertices,0,vertices.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }

        void LateUpdate()
        {
            if(!flock.isVisible || Time.deltaTime==0) return;
            Fly(Time.time);
            mesh.RecalculateNormals();
        }
    }
}
