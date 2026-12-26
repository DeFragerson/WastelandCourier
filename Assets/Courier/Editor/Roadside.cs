using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Authored groups plus repeatable understory scatter. Everything is placed once
// in the editor. No per-frame spawning, terrain changes or runtime random state.
public sealed class Roadside
{
    const string Root="Dry valley";
    const string Folder="Assets/Courier/Verge/";
    const string Prefab=Folder+Root+".prefab";
    readonly System.Random random=new(73817);
    readonly Dictionary<string,Material> paint=new();
    readonly Dictionary<string,MeshFilter> models=new();
    readonly Transform origin;
    readonly MeshCollider ground;
    Transform group;
    int trees, stones, tufts, contacts;

    [MenuItem("Courier/Rebuild roadside scenery")]
    public static void Bake()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(Application.isBatchMode) scene=EditorSceneManager.OpenScene("Assets/Scenes/HaulTest.unity");
        if(scene.path!="Assets/Scenes/HaulTest.unity")
            throw new InvalidOperationException("Open the HaulTest scene to rebuild the roadside.");
        if(!Application.isBatchMode && !EditorUtility.DisplayDialog("Rebuild roadside",
            "Replace the generated Dry valley prefab and its palette?","Rebuild","Cancel")) return;
        Create();
        EditorSceneManager.MarkSceneDirty(scene);
        if(Application.isBatchMode && !EditorSceneManager.SaveScene(scene)) throw new Exception("HaulTest scene was not written.");
    }

    public static void Create()
    {
        var terrain=GameObject.Find("Proving ground").GetComponent<MeshCollider>();
        Physics.SyncTransforms();
        var landscape=new Roadside(terrain);
        try
        {
            landscape.Populate();
            // Keep the scene diff small by updating the scenery prefab in place.
            var asset=PrefabUtility.SaveAsPrefabAsset(landscape.origin.gameObject,Prefab);
            if(!asset) throw new Exception("Unable to create the roadside prefab.");
            var old=GameObject.Find(Root);
            if(!old) PrefabUtility.InstantiatePrefab(asset);
            else if(!PrefabUtility.IsPartOfPrefabInstance(old)) throw new Exception("Unexpected non-prefab roadside.");
            AssetDatabase.SaveAssets();
            Debug.Log($"VERGE {landscape.trees} trees, {landscape.stones} rocks, {landscape.tufts} brush and grasses, {landscape.contacts} static colliders");
        }
        finally { Object.DestroyImmediate(landscape.origin.gameObject); }
    }

    Roadside(MeshCollider ground)
    {
        this.ground=ground;
        origin=new GameObject("Valley staging").transform;
        void Tone(string name,string hex)
        {
            string file=Folder+"Pigments/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(file);
            if(!mat)
            {
                mat=new Material(Shader.Find("Universal Render Pipeline/Lit")) {name=name};
                AssetDatabase.CreateAsset(mat,file);
            }
            if(!ColorUtility.TryParseHtmlString("#"+hex,out var color)) throw new Exception(name);
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",.06f);
            EditorUtility.SetDirty(mat);
            paint.Add(name,mat);
        }
        Tone("Shale","626273"); Tone("Siltstone","958071"); Tone("Granite","80797b");
        Tone("Rust rock","ab7055"); Tone("Escarpment","776073");
        Tone("Bark","573d39"); Tone("Birch","c3b395"); Tone("Pine","36595a");
        Tone("Juniper","485f51"); Tone("Sage","778354"); Tone("Alder","885532");
        Tone("Sumac","bd5735"); Tone("Amber leaf","d99036");
        Tone("Tawny","b49249"); Tone("Reed","ceaa69");
    }

    float Rand(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
    int Pick(int max) => random.Next(max);

    void Group(string title)
    {
        group=new GameObject(title).transform;
        group.SetParent(origin,false);
    }

    // Distance to either straight or either semicircle of the 32 m-radius course.
    static float Verge(Vector2 p) => Mathf.Abs(new Vector2(p.x-32,p.y-Mathf.Clamp(p.y,-20,100)).magnitude-32);
    static Vector2 Station(float s,float across)
    {
        var p=TestTrack.Center(s);
        var ahead=TestTrack.Center(s+.1f)-TestTrack.Center(s-.1f);
        return new Vector2(p.x,p.z)+new Vector2(ahead.z,-ahead.x).normalized*across;
    }

    MeshFilter Model(string key)
    {
        if(models.TryGetValue(key,out var mf)) return mf;
        var src=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Models/"+key+".obj");
        if(!src) throw new Exception("Missing nature model "+key);
        return models[key]=src.GetComponentInChildren<MeshFilter>();
    }

    GameObject Place(string model,Vector2 p,Vector3 scale,float yaw,string colour,float sink,bool shadow=true)
    {
        // Ray against the actual track collider so sloped verges stay grounded.
        if(!ground.Raycast(new Ray(new Vector3(p.x,64,p.y),Vector3.down),out var hit,82))
            throw new Exception("No terrain at "+p);
        var source=Model(model);
        var go=new GameObject($"{model} {group.childCount+1:000}");
        var t=go.transform;
        t.SetParent(group,false);
        t.SetPositionAndRotation(hit.point-Vector3.up*sink,Quaternion.Euler(0,yaw,0));
        t.localScale=scale;
        go.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
        var slots=source.GetComponent<MeshRenderer>().sharedMaterials;
        for(int i=0;i<slots.Length;i++)
        {
            string pigment=slots[i].name switch {
                "White"=>"Birch","Black" or "Wood"=>"Bark","LightWood"=>"Reed",
                "Mushroom_Top"=>"Sumac","Mushroom_Bottom"=>"Birch",
                "DarkGreen"=>colour=="Amber leaf"?"Alder":colour=="Sumac"?"Alder":"Juniper",
                _=>colour
            };
            slots[i]=paint[pigment];
        }
        var mr=go.AddComponent<MeshRenderer>();
        mr.sharedMaterials=slots;
        mr.shadowCastingMode=shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        mr.lightProbeUsage=LightProbeUsage.Off;
        mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return go;
    }

    void Solid(GameObject go)
    {
        go.AddComponent<MeshCollider>().sharedMesh=go.GetComponent<MeshFilter>().sharedMesh;
        contacts++;
    }

    void Tree(string key,Vector2 p,float height,string hue,float yaw)
    {
        if(Verge(p)<7.6f) return;
        float scale=height/Model(key).sharedMesh.bounds.max.y;
        var tree=Place(key,p,Vector3.one*scale,yaw,hue,.045f);
        // Only the solid trunk stops the courier. Leaves may overhang a walking path.
        var c=tree.AddComponent<CapsuleCollider>();
        c.radius=key.StartsWith("Birch")?.067f:.105f;
        c.height=height/scale*.64f;
        c.center=Vector3.up*(c.height*.5f-.065f);
        contacts++;
        trees++;
    }

    void Rock(int variant,Vector2 p,float width,float height,float depth,float yaw,string hue)
    {
        string name="Rock_"+variant;
        var bounds=Model(name).sharedMesh.bounds;
        var size=bounds.size;
        float margin=Mathf.Sqrt(width*width+depth*depth)*.5f;
        float clearance=Verge(p)-margin;
        if(clearance<(height>.38f?6.55f:5.3f)) return;
        // Keep the gravel clusters, nudging their inner edges clear of the road.
        if(clearance<6.1f)
        {
            var radial=p-new Vector2(32,Mathf.Clamp(p.y,-20,100));
            p+=radial.normalized*Mathf.Sign(radial.magnitude-32)*(6.1f-clearance);
        }
        // Centre asymmetric pivots on their intended footprint.
        Vector3 scale=new(width/size.x,height/bounds.max.y,depth/size.z);
        var offset=Quaternion.Euler(0,yaw,0)*Vector3.Scale(bounds.center,scale);
        var rock=Place(name,p-new Vector2(offset.x,offset.z),scale,yaw,hue,
            Mathf.Max(.035f,height*(variant==6?.22f:.09f)),height>.16f);
        Solid(rock);
        stones++;
    }

    void Scrub(Vector2 p,float radius,int count)
    {
        for(int i=0;i<count;i++)
        {
            var pos=p+new Vector2(Rand(-radius,radius),Rand(-radius,radius));
            if(Verge(pos)<5.9f || (pos.x<0 && pos.x> -6.6f && Mathf.Abs(pos.y)<5)) continue;
            int type=Pick(12);
            string key=type switch {0=>"Bush_1",1=>"Bush_2",2=>"Plant_2",3=>"Grass",4=>"Grass_2",_=>"Grass_Short"};
            bool bush=type<=1;
            float h=bush?Rand(.5f,1.08f):Rand(.24f,.62f);
            var b=Model(key).sharedMesh.bounds;
            float span=h/b.size.y*(bush?1.12f:1.7f);
            var hue=bush?(Pick(3)>0?"Sage":"Alder"):Pick(4) switch {0=>"Sage",1=>"Reed",_=>"Tawny"};
            Place(key,pos,new Vector3(span,h/b.size.y,span),Rand(0,360),hue,.025f,bush);
            tufts++;
        }
    }

    void Outcrop(Vector2 p,float span,int count,string hue)
    {
        float bearing=Rand(0,180);
        for(int i=0;i<count;i++)
        {
            float r=i==0?span:span*Rand(.22f,.74f);
            var pos=i==0?p:p+new Vector2(Rand(-span,span),Rand(-span,span))*.78f;
            int type=2+Pick(6);
            Rock(type,pos,r,r*Rand(.34f,.92f),r*Rand(.63f,1.22f),bearing+Rand(-28,28),
                i==0 || Pick(3)>0?hue:"Siltstone");
        }
        Scrub(p,span*.87f,6);
    }

    void Populate()
    {
        Group("Depot  ·  autumn marker");
        Tree("CommonTree_4",new(10.8f,7.2f),7.1f,"Amber leaf",113);
        Tree("BirchTree_Dead_1",new(14,4),4.3f,"Bark",-66);
        Tree("BirchTree_4",new(-11,11),6.7f,"Sumac",16);
        Tree("CommonTree_Dead_4",new(-9,-6),4.4f,"Bark",85);
        Tree("PineTree_2",new(15,-11),6.1f,"Pine",45);
        Tree("PineTree_5",new(12,-13),4.4f,"Juniper",160);
        Outcrop(new(10.6f,2.7f),3.65f,5,"Shale");
        Outcrop(new(-10.3f,4.9f),3.4f,4,"Granite");
        Outcrop(new(12.2f,-7.8f),4.1f,5,"Siltstone");
        Scrub(new(-8,-1),2.2f,8);
        Solid(Place("TreeStump",new(-8,1),Vector3.one*.95f,52,"Sage",.07f));
        Solid(Place("WoodLog",new(-9,-2.1f),Vector3.one*.86f,27,"Sage",.07f));

        Group("Ruts  ·  slate cut");
        Rock(1,new(-15,20),6.5f,7.1f,5.3f,22,"Shale");
        Rock(3,new(-11.9f,17.3f),5.9f,3.3f,7.4f,54,"Granite");
        Rock(6,new(-16.1f,24),8.2f,6.1f,9.4f,83,"Siltstone");
        Tree("PineTree_3",new(-10.8f,23),7.5f,"Juniper",85);
        Tree("PineTree_2",new(-12.3f,26),9.2f,"Pine",250);
        Tree("PineTree_5",new(-9.1f,28),4.7f,"Juniper",115);
        Tree("CommonTree_Dead_2",new(9,25),6.1f,"Bark",20);
        Tree("BirchTree_1",new(14,24),5.4f,"Amber leaf",30);
        Outcrop(new(11,19.5f),4,4,"Granite");
        Outcrop(new(-10,34),3.8f,4,"Shale");
        Outcrop(new(14,43),7.6f,5,"Rust rock");
        Outcrop(new(-16,56),7,4,"Granite");
        Outcrop(new(10.4f,62),3.6f,5,"Shale");

        Group("Rise  ·  pine break");
        for(int i=0;i<21;i++)
        {
            float s=Rand(47,103);
            float offset=(i%3==0?1:-1)*Rand(9.8f,29);
            string species=Pick(3) switch {0=>"PineTree_2",1=>"PineTree_3",_=>"PineTree_5"};
            Tree(species,Station(s,offset),Rand(3.6f,10.6f),Pick(2)==0?"Pine":"Juniper",Rand(0,360));
        }
        Outcrop(new(14,82),5.7f,5,"Siltstone");
        Outcrop(new(-10,89),4,4,"Shale");
        Tree("BirchTree_Dead_3",new(9,98),4.75f,"Bark",60);
        Tree("CommonTree_4",new(-11,101),6.6f,"Sumac",194);

        Group("High bend  ·  exposed granite");
        for(int i=0;i<10;i++)
        {
            float station=108+i*10;
            Outcrop(Station(station,i%3==2?-14:Rand(10,18)),Rand(2.1f,5.3f),4,"Granite");
            if(i%2==0) Tree("CommonTree_Dead_4",Station(station+4,10.5f),Rand(3,5),"Bark",Rand(0,360));
        }
        Group("Descent  ·  birch hollow");
        for(int i=0;i<17;i++)
        {
            float station=Rand(208,253);
            var pos=Station(station,(i%3==1?1:-1)*Rand(10,22));
            string key=i%5==0?"BirchTree_Dead_3":i%2==0?"BirchTree_1":"BirchTree_4";
            Tree(key,pos,Rand(4.5f,8.8f),i%3==2?"Sumac":"Amber leaf",Rand(0,360));
        }
        Outcrop(new(77,94),6.5f,5,"Siltstone");
        Outcrop(new(54,72),3.5f,4,"Shale");
        Outcrop(new(77,46),4.5f,4,"Rust rock");

        Group("Return  ·  dry creek");
        for(int i=0;i<13;i++)
        {
            float s=288+i*11+Rand(-2,2);
            var p=Station(s,(i%3==1?-1:1)*Rand(9,18));
            Outcrop(p,Rand(2.6f,5.2f),3,i%2==0?"Shale":"Siltstone");
            if(i%3==0)
                Tree("CommonTree_1",p+new Vector2(3,3),Rand(4,8),i%2==0?"Sage":"Amber leaf",Rand(0,360));
            else if(i%3==2)
                Tree("CommonTree_Dead_2",p+new Vector2(-4,-3),Rand(3.8f,6.6f),"Bark",Rand(0,360));
        }
        Group("Valley floor");
        Outcrop(new(30,39),14,6,"Rust rock");
        Outcrop(new(31,-4),9.4f,5,"Granite");
        Outcrop(new(38,81),10.5f,5,"Shale");
        for(int i=0;i<38;i++)
        {
            var p=Station(Rand(4,437),(i%2==0?1:-1)*Rand(24,67));
            if(Verge(p)<19) continue;
            Tree((i%4) switch {0=>"CommonTree_1",1=>"PineTree_5",2=>"CommonTree_Dead_2",_=>"PineTree_3"},
                p,Rand(4.5f,9.8f),i%5==0?"Sumac":i%2==0?"Sage":"Pine",Rand(0,360));
        }

        Group("Shoulders  ·  gravel and tussocks");
        for(int i=0;i<72;i++)
        {
            var p=Station(i*6f+Rand(0,4),(i%2==0?1:-1)*Rand(6.4f,9));
            Scrub(p,1.18f,2+Pick(4));
            for(int j=0;j<2;j++)
            {
                float d=Rand(.22f,.85f);
                Rock(3+Pick(5),p+new Vector2(Rand(-1,1),Rand(-1,1)),d,d*.37f,d*.8f,Rand(0,180),j==0?"Siltstone":"Granite");
            }
        }

        // Reuse the faceted rocks at geological scale for broken silhouettes.
        Group("Distant rim");
        for(int i=0;i<32;i++)
        {
            float a=i*Mathf.PI/16;
            var p=new Vector2(32+Mathf.Cos(a)*Rand(121,153),40+Mathf.Sin(a)*Rand(158,204));
            // Leave the east and south open to the sky. Narrow individual
            // buttes punctuate lower shelves instead of enclosing the valley.
            float h=Rand(8,27);
            if(i%6==1) h*=1.46f;
            if(i==9 || i==10 || i==8 || i==21 || i==22) h*=.57f;
            Rock((i%5) switch {0=>1,1=>5,2=>7,3=>3,_=>6},p,Rand(30,68),h,Rand(32,64),Rand(-60,60),"Escarpment");
            Rock(7,Vector2.Lerp(new Vector2(32,40),p,.80f),Rand(34,63),h*.52f,Rand(29,55),Rand(-45,45),"Granite");
        }

        // A few distinct silhouettes visible when looking sideways from the cab.
        Group("West ledge");
        Outcrop(new(-29,-7),10,5,"Shale");
        Outcrop(new(-43,12),12,5,"Siltstone");
        Outcrop(new(-24,34),6.4f,5,"Rust rock");
        Tree("CommonTree_Dead_2",new(-23,-1),7.5f,"Bark",40);
        Tree("PineTree_2",new(-32,3),9,"Pine",95);
        Tree("PineTree_3",new(-30,7),7.3f,"Juniper",140);
        Tree("PineTree_5",new(-26,5),4.1f,"Sage",20);
        Tree("BirchTree_1",new(-20,-15),6.9f,"Sumac",60);
        Tree("BirchTree_Dead_3",new(-18,-12),5,"Bark",90);
        Solid(Place("TreeStump",new(9.5f,11.4f),Vector3.one*.8f,40,"Sage",.07f));
        Scrub(new(10,7),2.3f,8);
        Scrub(new(-11,11),2.7f,7);
        Scrub(new(-16,-4),3.5f,6);

        Group("Outer valley");
        for(int i=0;i<18;i++)
        {
            var p=Station(i*TestTrack.Length/18+5,-Rand(27,54));
            Outcrop(p,Rand(5,14),3,i%4==2?"Rust rock":"Granite");
            var species=i%3==0?"CommonTree_4":"PineTree_2";
            Tree(species,p+new Vector2(8,2),Rand(5,10),i%3==0?"Amber leaf":"Pine",Rand(0,360));
        }
    }
}
