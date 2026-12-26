using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor-only bake. Both the truck and loose cargo ride one continuous surface,
// including the shoulders. Paint and flexible guide posts have no colliders.
public static class TestTrack
{
    const float Radius = 32f;
    const float Arc = Radius * Mathf.PI;
    const float Back = 100f + Arc;
    public const float Length = 240f + 2f * Arc;
    public const float Stop = Back + 79f;
    const string Folder = "Assets/Courier/Track";

    static float Ease(float a, float b, float t) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a,b,t));

    static Vector3 Layout(float s, out Vector3 right)
    {
        s = Mathf.Repeat(s, Length);
        if (s < 100f || s >= Length - 20f)
        {
            right = Vector3.right;
            return Vector3.forward * (s < 100f ? s : s - Length);
        }
        if (s >= Back && s < Back + 120f)
        {
            right = Vector3.left;
            return new Vector3(64f, 0f, 100f - (s - Back));
        }
        bool north = s < Back;
        float a = north ? (s - 100f) / Radius : Mathf.PI + (s - Back - 120f) / Radius;
        right = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
        return new Vector3(Radius, 0f, north ? 100f : -20f) - right * Radius;
    }

    static float Hump(float x, float centre, float radius) =>
        0.5f + 0.5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01(Mathf.Abs(x-centre) / radius));

    static Vector3 Surface(float s, float x)
    {
        s = Mathf.Repeat(s, Length);
        Vector3 p = Layout(s, out Vector3 right) + right*x;
        float rise = 6.2f * (Ease(65f,100f,s) - Ease(Back+4f,Back+62f,s));
        // Inside of the first turn sits high. Fade the verge to a flat run-off.
        float bank = 0.103f * Mathf.Clamp(x,-6f,6f) * (Ease(99f,121f,s)-Ease(Back-22f,Back,s));
        p.y = (rise + bank) * (1f - Ease(7f,30f,Mathf.Abs(x)));
        if (s >= 23f && s <= 64f)
        {
            float rut = Hump(x,-0.9f,0.83f) * (0.17f*Hump(s,28f,4.5f) + 0.15f*Hump(s,40f,4.8f))
                      + Hump(x, 0.9f,0.83f) * (0.20f*Hump(s,34f,4.2f) + 0.11f*Hump(s,42f,3.6f));
            float bumps = 0.145f*Hump(s,53f,2.4f) + 0.205f*Hump(s,60f,2.8f);
            p.y += bumps * (1f - Ease(2f,5f,Mathf.Abs(x))) - rut;
        }
        return p;
    }

    public static Vector3 Center(float s) => Surface(s,0f);

    static T Save<T>(T source, string file) where T : Object
    {
        string path = Folder + "/" + file;
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
        {
            AssetDatabase.CreateAsset(source,path);
            return source;
        }
        EditorUtility.CopySerialized(source,asset);
        Object.DestroyImmediate(source);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static Material Paint(string name, string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex,out Color color);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        mat.SetColor("_BaseColor",color);
        mat.SetFloat("_Smoothness",0.04f);
        return Save(mat,name+".mat");
    }

    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Courier","Track");
        var track = new GameObject("Proving ground");
        Material[] palette = {
            Paint("Hardpan","857D64"), Paint("Gravel","9A876C"), Paint("Dust","C2A681"),
            Paint("Packed earth","AE926F"), Paint("Wheel paths","9B7D60"), Paint("Ruts","725945")
        };
        var rows = new List<float>();
        for (int i=0; i<200; i++) rows.Add(i*0.5f);
        for (int i=0; i<202; i++) rows.Add(100f+Arc*i/202f);
        for (int i=0; i<240; i++) rows.Add(Back+i*0.5f);
        for (int i=0; i<202; i++) rows.Add(Back+120f+Arc*i/202f);
        for (int i=0; i<40; i++) rows.Add(Length-20f+i*0.5f);
        float[] columns = {-240,-48,-30,-24,-19,-15,-11,-8,-6,-5,-4.65f,-3,-2,-1.6f,-1.27f,-0.9f,-0.53f,-0.24f,0,
            0.24f,0.53f,0.9f,1.27f,1.6f,2,3,4.65f,5,6,8,11,15,19,24,30,31};
        var verts = new List<Vector3>();
        var faces = new List<int>[palette.Length];
        for (int k=0;k<faces.Length;k++) faces[k] = new List<int>();
        int n = columns.Length;
        for (int i=0;i<rows.Count;i++)
        {
            float s = rows[i];
            for (int j=0;j<n;j++)
            {
                float x = columns[j];
                float edge = Mathf.Abs(x);
                if (edge >= 4.6f && edge <= 6f)
                    x += 0.28f*Mathf.Sin(0.7f*s) + 0.11f*Mathf.Sin(2.4f*s);
                verts.Add(Surface(s,x));
                if (j==n-1) continue;
                float mid = Mathf.Abs((columns[j]+columns[j+1])*0.5f);
                int band = mid > 6f ? 0 : mid > 5f ? 1 : mid > 4.65f ? 2 :
                    mid < 1.27f && mid > 0.53f ? (verts[^1].y < -0.04f && s<48 ? 5 : 4) : 3;
                int a = i*n+j, b = ((i+1)%rows.Count)*n+j;
                faces[band].AddRange(new[]{a,b,a+1,a+1,b,b+1});
            }
        }
        // Infill the last two metres in the centre with a coplanar fan.
        int hub = verts.Count;
        verts.Add(new Vector3(32f,0f,40f));
        for (int i=0;i<rows.Count;i++)
            faces[0].AddRange(new[]{i*n+n-1, ((i+1)%rows.Count)*n+n-1, hub});
        Mesh mesh = new Mesh {name = "Test loop"};
        mesh.SetVertices(verts);
        mesh.subMeshCount = faces.Length;
        for(int k=0;k<faces.Length;k++) mesh.SetTriangles(faces[k],k);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh = Save(mesh,"Test loop.asset");
        track.AddComponent<MeshFilter>().sharedMesh = mesh;
        track.AddComponent<MeshRenderer>().sharedMaterials = palette;
        track.AddComponent<MeshCollider>().sharedMesh = mesh;

        Visuals(track.transform);
        AssetDatabase.SaveAssets();
    }

    static void Visuals(Transform parent)
    {
        var chalk = Paint("Limestone","FFF1C7");
        var steel = Paint("Graphite","34373A");
        var orange = Paint("Signal","FF792E");
        var red = Paint("Brake","C73C28");
        // Batch the guide posts and stencils by material into one render-only mesh.
        var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var cube = primitive.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(primitive);
        var blocks = new Dictionary<Material,List<CombineInstance>>();
        void Block(Vector3 p, Vector3 size, Material mat, float yaw=0f)
        {
            if(!blocks.ContainsKey(mat)) blocks.Add(mat, new List<CombineInstance>());
            blocks[mat].Add(new CombineInstance {
                mesh = cube, transform = Matrix4x4.TRS(p,Quaternion.Euler(0,yaw,0),size)
            });
        }
        void Post(float s,float x,Material cap,float h)
        {
            var p = Surface(s,x);
            Layout(s,out var right);
            float yaw = Mathf.Atan2(-right.z,right.x)*Mathf.Rad2Deg;
            Block(p+Vector3.up*(h*0.5f-0.15f), new Vector3(0.18f,h+0.3f,0.16f),steel,yaw);
            Block(p+Vector3.up*(h-0.16f), new Vector3(0.20f,0.25f,0.18f),cap,yaw);
        }
        for(int i=0;i<40;i++)
        {
            float s=Length*i/40f;
            if(Mathf.Abs(s-Stop)<6f) continue;
            bool warn=(s>21f && s<=66.1f) || (s>95f && s<Back);
            Post(s,-5.65f,warn?orange:chalk,1f);
            if(!warn || i%2==0) Post(s,5.65f,warn?orange:chalk,1f);
        }
        for(int side=-1;side<=1;side+=2)
        {
            Post(Stop,5.6f*side,red,1.7f);
            Block(Surface(Stop,5.6f*side)+1.5f*Vector3.up,new Vector3(0.78f,0.78f,0.22f),red);
            Block(Surface(Stop,5.6f*side)+1.5f*Vector3.up,new Vector3(0.54f,0.14f,0.23f),chalk);
            Block(new Vector3(0.61f*side,0.012f,12f),new Vector3(0.25f,0.022f,2f),chalk,-39f*side);
        }
        Block(Center(Stop)+0.014f*Vector3.up,new Vector3(9.25f,0.025f,0.58f),chalk);
        Block(Center(Stop-1f)+0.014f*Vector3.up,new Vector3(9.25f,0.025f,0.22f),red);

        // Stencil faces traffic arriving from the descent, reading towards -Z.
        string[] stencil = {
            "1111 11111 1111 1111",
            "1000 00100 1001 1001",
            "1000 00100 1001 1001",
            "1111 00100 1001 1111",
            "0001 00100 1001 1000",
            "0001 00100 1001 1000",
            "1111 00100 1111 1000"
        };
        for(int z=0; z<stencil.Length; z++)
        {
            string line = stencil[z];
            for(int x=0; x<line.Length; x++)
            {
                if (line[x]!='1') continue;
                int left = x;
                while(x+1<line.Length && line[x+1]=='1') x++;
                float dx = (line.Length-1-left-x)*0.145f;
                Block(Center(Stop-3.4f)+new Vector3(dx,0.015f,(z-3)*0.45f),
                    new Vector3((x-left+1)*0.29f,0.025f,0.45f),chalk);
            }
        }
        var materials = blocks.Keys.ToArray();
        var groups = new CombineInstance[materials.Length];
        for(int i=0; i<groups.Length; i++)
        {
            var group = new Mesh();
            group.CombineMeshes(blocks[materials[i]].ToArray());
            groups[i] = new CombineInstance { mesh = group };
        }
        var markers = new Mesh {name="Course markings"};
        markers.CombineMeshes(groups,false,false);
        foreach(var group in groups) Object.DestroyImmediate(group.mesh);
        var guides = new GameObject("Guide posts and markings");
        guides.transform.SetParent(parent,false);
        guides.AddComponent<MeshFilter>().sharedMesh = Save(markers,"Course markings.asset");
        guides.AddComponent<MeshRenderer>().sharedMaterials = materials;
    }
}
