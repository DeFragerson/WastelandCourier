using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Quaternius Zombie Apocalypse Kit. The source and license for each OBJ are in Depot/Sources.txt.
public static class DepotProps
{
    const string Folder = "Assets/Courier/Depot/";

    public static Rigidbody[] Create()
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Zombie_Atlas.png");
        if (!texture) throw new System.IO.FileNotFoundException("Missing depot texture atlas");
        var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Salvage.mat");
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Salvage" };
            AssetDatabase.CreateAsset(material, Folder + "Salvage.mat");
        }
        material.SetTexture("_BaseMap",texture);
        material.SetFloat("_Smoothness",.17f);
        EditorUtility.SetDirty(material);

        var cargo = new List<Rigidbody>();
        var group = new GameObject("Salvage depot").transform;
        void Add(string model, string label, float kg, float x, float z, float angle, bool convex = false)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + model + ".obj");
            if (!source) throw new System.IO.FileNotFoundException("Missing depot model " + model);
            var mesh = source.GetComponentInChildren<MeshFilter>().sharedMesh;
            var item = new GameObject(label);
            item.transform.SetParent(group, false);
            item.transform.SetPositionAndRotation(new Vector3(x,.015f-mesh.bounds.min.y,z),Quaternion.Euler(0,angle,0));
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = material;
            // Convex hulls allow the drum and wheel to roll on the ground. The
            // rectangular loads use boxes with flat faces for stable stacking.
            if (convex)
            {
                var hull = item.AddComponent<MeshCollider>();
                hull.convex = true;
                hull.sharedMesh = mesh;
            }
            else
            {
                var box = item.AddComponent<BoxCollider>();
                box.size = mesh.bounds.size;
                box.center = mesh.bounds.center;
            }
            var tag=item.AddComponent<Courier.CargoIdentity>();
            tag.kind=model.ToLowerInvariant();
            tag.id="depot."+tag.kind;
            var body = item.AddComponent<Rigidbody>();
            body.mass = kg;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            cargo.Add(body);
        }

        // The inside row leaves two spaces at -1 m and -2 m for HaulTrial's spare crates.
        Add("Barrel", "Fuel drum", 96, -3.32f,-3.00f, 30, true);
        Add("Wheel", "Spare tire", 14, -3.34f,-3.86f, 0, true);
        Add("Chest", "Field kit", 11, -3.36f,-.04f, 81);
        Add("TrafficCone_2", "Traffic cone", 5, -3.13f,.92f, 31, true);
        Add("PlasticBarrier", "Road barrier", 19, -3.79f,1.83f, -6);
        Add("Pallet", "Wood pallet", 24, -4.65f,-3.52f, 4);
        Add("Couch", "Salvaged sofa", 64, -4.72f,-1.66f, 90, true);
        Add("Chest_Special", "Tool chest", 37, -4.23f,.04f, 89);
        Add("Pipes", "Pipe bundle", 78, -5.03f,.99f, 3, true);
        return cargo.ToArray();
    }
}
