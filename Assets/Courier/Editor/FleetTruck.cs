using Courier;
using Ezereal;
using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

// Adapted CC0 Kenney delivery-flat. Only the bake reads the source geometry.
public static class FleetTruck
{
    const float TireWidth = 1.15f;
    const float TireScale = TireWidth * 1.1f;
    const string Folder = "Assets/Courier/Fleet/";

    static T Store<T>(T obj, string file) where T : Object
    {
        string path = Folder + file;
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
        {
            AssetDatabase.CreateAsset(obj,path);
            return obj;
        }
        EditorUtility.CopySerialized(obj,asset);
        EditorUtility.SetDirty(asset);
        Object.DestroyImmediate(obj);
        return asset;
    }

    static Material Paint(string name, string hex, float emission=0)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name=name};
        ColorUtility.TryParseHtmlString("#"+hex,out Color color);
        material.SetColor("_BaseColor",color);
        material.SetFloat("_Smoothness",name == "Glass" ? .56f : .18f);
        if (emission > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",color*emission);
        }
        return Store(material,name+".mat");
    }

    static Mesh ReadMesh(string name, Material[] palette, out Material[] used)
    {
        var colors = new List<Material>();
        var sub = new List<List<int>>();
        var points = new List<Vector3>();
        using var r = new BinaryReader(File.OpenRead(Folder+"Source~/"+name+".bin"));
        while (r.BaseStream.Position < r.BaseStream.Length)
        {
            var mat = palette[r.ReadByte()];
            int index = colors.IndexOf(mat);
            if (index < 0)
            {
                index = colors.Count;
                colors.Add(mat);
                sub.Add(new List<int>());
            }
            for(int j=0; j<3; j++)
            {
                sub[index].Add(points.Count);
                points.Add(new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()));
            }
        }
        var mesh = new Mesh {name=name};
        mesh.SetVertices(points);
        mesh.subMeshCount = colors.Count;
        for (int i=0; i<sub.Count; i++) mesh.SetTriangles(sub[i],i);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        used = colors.ToArray();
        return Store(mesh,name+".asset");
    }

    public static void Fit(GameObject car, EzerealCarController driver)
    {
        car.name = "Courier 07 - Tandem flatbed";
        var truck = driver.vehicleRB.transform;
        // Preserve the input, motor, lighting and audio wiring.
        foreach (var r in car.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
        foreach (var c in car.GetComponentsInChildren<Collider>(true)) if (c is not WheelCollider) c.enabled=false;
        Material[] palette = {
            Paint("Olive","757B55"), Paint("Steel","484D46"), Paint("Rubber","25272A"),
            Paint("Glass","334D58"), Paint("Oak","836B4C"), Paint("Field green","535D40"),
            Paint("Stencil","F4E7C2"), Paint("Amber","EF912F"), Paint("Ruby","A22924"),
            Paint("Galvanized","83857A"), Paint("Ash","786247")
        };
        Mesh body = ReadMesh("Convoy",palette,out var coat);
        Mesh rubber = ReadMesh("Tire",palette,out var tread);

        Transform Node(string name, Transform parent, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=at;
            return t;
        }
        void Draw(Transform t, Mesh mesh, Material[] materials)
        {
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
        }
        var shell = Node("Olive cargo body",truck,Vector3.zero);
        Draw(shell,body,coat);
        void BoundsBox(string name, float x,float y,float z,float width,float height,float depth)
        {
            var c = Node(name,shell,new Vector3(x,y,z)).gameObject.AddComponent<BoxCollider>();
            c.size = new Vector3(width,height,depth);
        }
        BoundsBox("Cab",0,1.34f,.365f,1.92f,1.79f,1.33f);
        BoundsBox("Bonnet",0,.93f,1.76f,1.38f,.79f,1.46f);
        BoundsBox("Bumper",0,.48f,2.56f,2.16f,.25f,.22f);
        BoundsBox("Bed",0,.772f,-2.05f,2.24f,.256f,3.46f);
        BoundsBox("Headboard",0,1.43f,-.35f,2.22f,1.06f,.1f);
        BoundsBox("Tailgate",0,1.145f,-3.740f,2.28f,.55f,.08f);
        BoundsBox("Rear sill",0,.538f,-3.68f,2.23f,.246f,.21f);
        BoundsBox("Frame",0,.496f,-1.88f,1.16f,.314f,3.73f);
        foreach(int side in new[]{-1,1})
        {
            BoundsBox("Sideboard",1.10f*side,1.146f,-2.05f,.08f,.55f,3.37f);
            BoundsBox("Fuel tank",.75f*side,.53f,-.71f,.5f,.40f,.63f);
            BoundsBox("Front fender",.88f*side,.868f,1.52f,.40f,.402f,1.48f);
        }

        // Lower each hub by the extra radius so the tread clears the deck
        // throughout the suspension stroke. Lift body and freight together.
        float radius = driver.frontLeftWheelCollider.radius;
        float axleDrop = .125f + radius * (TireScale - TireWidth);
        float lift = axleDrop + radius * (TireScale - 1);
        car.transform.position += Vector3.up * lift;
        driver.vehicleRB.centerOfMass -= Vector3.up * lift;
        foreach (var wheel in truck.GetComponentsInChildren<WheelCollider>())
        {
            wheel.transform.position -= truck.up * axleDrop;
            wheel.radius *= TireScale;
        }
        // Maintain the same tractive and braking forces at the contact patches.
        driver.horsePower *= TireScale;
        driver.brakePower *= TireScale;
        driver.handbrakeForce *= TireScale;

        // Hubs have unscaled axes so wheel pose updates are independent of body art.
        Transform Hub(WheelCollider wheel)
        {
            var hub = Node(wheel.name+" hub",truck,truck.InverseTransformPoint(wheel.transform.position));
            var tire = Node("Tread",hub,Vector3.zero);
            tire.localScale = new Vector3(TireWidth,TireScale,TireScale);
            if(hub.localPosition.x<0) tire.localRotation=Quaternion.Euler(0,180,0);
            Draw(tire,rubber,tread);
            return hub;
        }
        var controller = new SerializedObject(driver);
        controller.FindProperty("frontLeftWheelMesh").objectReferenceValue=Hub(driver.frontLeftWheelCollider);
        controller.FindProperty("frontRightWheelMesh").objectReferenceValue=Hub(driver.frontRightWheelCollider);
        controller.FindProperty("rearLeftWheelMesh").objectReferenceValue=Hub(driver.rearLeftWheelCollider);
        controller.FindProperty("rearRightWheelMesh").objectReferenceValue=Hub(driver.rearRightWheelCollider);
        controller.ApplyModifiedPropertiesWithoutUndo();

        WheelCollider Trailing(WheelCollider driven)
        {
            Vector3 p=truck.InverseTransformPoint(driven.transform.position);
            p.z = -2.59f;
            var wheel = Node("Trailing wheel",truck,p).gameObject.AddComponent<WheelCollider>();
            wheel.center=driven.center;
            wheel.radius=driven.radius;
            wheel.suspensionDistance=driven.suspensionDistance;
            wheel.mass=driven.mass;
            wheel.forceAppPointDistance=driven.forceAppPointDistance;
            wheel.forwardFriction=driven.forwardFriction;
            var grip = driven.sidewaysFriction;
            grip.stiffness=.52f;
            wheel.sidewaysFriction=grip;
            var spring = driven.suspensionSpring;
            spring.spring=25500;
            spring.damper=3200;
            driven.suspensionSpring=spring;
            spring.spring=16500;
            spring.damper=2100;
            wheel.suspensionSpring=spring;
            return wheel;
        }
        var tandem=truck.gameObject.AddComponent<FleetAxle>();
        tandem.left=Trailing(driver.rearLeftWheelCollider);
        tandem.right=Trailing(driver.rearRightWheelCollider);
        tandem.leftHub=Hub(tandem.left);
        tandem.rightHub=Hub(tandem.right);

        // Rebind stop, reverse and turn lamp faces to the vendor's existing switches.
        var lights = new SerializedObject(driver.GetComponent<EzerealLightController>());
        void Lamps(string field,Material mat,float x,float y,float width,int direction=0)
        {
            var slots = lights.FindProperty(field);
            slots.arraySize=direction==0?2:1;
            for (int i=0; i<slots.arraySize; i++)
            {
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(lamp.GetComponent<BoxCollider>());
                lamp.name=field;
                lamp.transform.SetParent(shell,false);
                lamp.transform.localPosition=new Vector3(x*(direction==0?2*i-1:direction),y,-3.814f);
                lamp.transform.localScale=new Vector3(width,.121f,.018f);
                lamp.GetComponent<MeshRenderer>().sharedMaterial=mat;
                lamp.SetActive(false);
                slots.GetArrayElementAtIndex(i).objectReferenceValue=lamp;
            }
        }
        Lamps("brakeLights",Paint("Stop","FF2715",2f),.87f,.588f,.202f);
        Lamps("reverseLights",Paint("Reverse","FFF4DE",1f),.56f,.48f,.17f);
        var signal = Paint("Indicator","FFA625",2f);
        Lamps("leftTurnLights",signal,1.039f,.588f,.105f,-1);
        Lamps("rightTurnLights",signal,1.039f,.588f,.105f,1);
        lights.ApplyModifiedPropertiesWithoutUndo();
        FitBeams(driver);
        driver.vehicleRB.ResetInertiaTensor();
    }

    // The original lamp controls still switch the beams and illuminated faces.
    // Aim them from the tandem's own headlamp housings, outside the brush guard.
    static void FitBeams(EzerealCarController driver)
    {
        var body=driver.vehicleRB.transform;
        var lights=new SerializedObject(driver.GetComponent<EzerealLightController>());
        var heads=lights.FindProperty("lowBeamHeadlights");
        var tails=lights.FindProperty("rearLights");
        Transform shell=body.Find("Olive cargo body");
        GameObject Lens(string name,Vector3 point,Vector3 size,string material)
        {
            var lens=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(lens.GetComponent<BoxCollider>());
            lens.name=name;
            lens.transform.SetParent(shell,false);
            lens.transform.localPosition=point;
            lens.transform.localScale=size;
            lens.GetComponent<MeshRenderer>().sharedMaterial=
                AssetDatabase.LoadAssetAtPath<Material>(Folder+material+".mat");
            lens.SetActive(false);
            return lens;
        }

        heads.arraySize=tails.arraySize=2;
        for(int i=0;i<2;i++)
        {
            int side=i==0?1:-1;
            heads.GetArrayElementAtIndex(i).objectReferenceValue=Lens("Headlamp",
                new Vector3(.81f*side,.838f,2.511f),new Vector3(.25f,.234f,.007f),"Reverse");
            tails.GetArrayElementAtIndex(i).objectReferenceValue=Lens("Tail marker",
                new Vector3(.87f*side,.553f,-3.826f),new Vector3(.19f,.032f,.004f),"Stop");
            foreach(bool high in new[]{false,true})
            {
                var pair=lights.FindProperty(high?"highBeamSpotlights":"lowBeamSpotlights");
                var spot=(GameObject)pair.GetArrayElementAtIndex(i).objectReferenceValue;
                var beam=spot.GetComponent<Light>();
                spot.transform.position=body.TransformPoint(.81f*side,.84f,2.67f);
                spot.transform.rotation=body.rotation*Quaternion.Euler(high?3:7,3*side,0);
                beam.color=new Color(1,.86f,.61f);
                beam.range=high?54:30;
                beam.spotAngle=high?38:60;
                beam.innerSpotAngle=high?15:21;
                beam.intensity=high?228:92;
            }
        }
        lights.ApplyModifiedPropertiesWithoutUndo();
    }
}
