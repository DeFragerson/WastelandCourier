using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

using Ezereal;
using Courier;

public static class MakeTrial
{
    const string Path = "Assets/Scenes/HaulTest.unity";
    static GameObject Spawn(string path)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        return go;
    }
    static T Save<T>(T asset,string name) where T : Object
    {
        string file = "Assets/Courier/"+name;
        var current = AssetDatabase.LoadAssetAtPath<T>(file);
        if (!current) { AssetDatabase.CreateAsset(asset,file); return asset; }
        EditorUtility.CopySerialized(asset,current);
        EditorUtility.SetDirty(current);
        Object.DestroyImmediate(asset);
        return current;
    }

    [MenuItem("Courier/Rebuild HaulTest scene")]
    public static void Make()
    {
        if (!Application.isBatchMode && (!EditorUtility.DisplayDialog("Rebuild test course","Overwrite HaulTest and its generated assets?","Rebuild","Cancel") || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        TestTrack.Create();
        Roadside.Create();
        var light = new GameObject("Afternoon sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1,.923f,.81f);
        light.intensity = 1.65f;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(41,-52,0);
        RenderSettings.sun = light;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.68f,.75f,.82f);
        RenderSettings.ambientEquatorColor = new Color(.56f,.55f,.49f);
        RenderSettings.ambientGroundColor = new Color(.36f,.31f,.27f);
        var car = Spawn("Assets/Ezereal Assets/Ezereal Car Controller/Prefabs/Electric Truck - Ready To Drive.prefab");
        var driver = car.GetComponentInChildren<EzerealCarController>();
        Object.DestroyImmediate(driver.GetComponent<Restart>());
        Object.DestroyImmediate(driver.GetComponent<EzerealCameraController>());
        foreach (var c in car.GetComponentsInChildren<Canvas>(true)) c.gameObject.SetActive(false);
        foreach (var c in car.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
        driver.isStarted = true;
        driver.driveType = DriveTypes.AWD;
        driver.currentGear = AutomaticGears.Drive;
        // Scale the whole torque vs speed curve. FleetTruck.Fit then compensates
        // for tire radius, preserving this reduction at the contact patch.
        const float pace = .75f;
        driver.horsePower = 465 * pace;
        driver.brakePower = 1460;
        driver.maxForwardSpeed = 82 * pace;
        driver.maxReverseSpeed = 16 * pace;
        driver.decelerationSpeed = .14f;
        driver.steeringSpeed = 4.2f;
        driver.maxSteerAngle = 30;
        var body = driver.vehicleRB;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.centerOfMass = new Vector3(0,.57f,.02f);
        foreach(var wheel in car.GetComponentsInChildren<WheelCollider>())
        {
            wheel.mass = 48;
            var spring = wheel.suspensionSpring;
            spring.spring = 42500;
            spring.damper = 5100;
            wheel.suspensionSpring = spring;
            var grip = wheel.sidewaysFriction;
            grip.stiffness = 1.24f;
            wheel.sidewaysFriction = grip;
        }
        FleetTruck.Fit(car,driver);
        BedResistance.Bind(body,null);
        var view = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
        view.tag = "MainCamera";
        var trial = view.AddComponent<HaulTrial>();
        trial.driver = driver;
        trial.depot = DepotProps.Create();
        trial.chase = view.GetComponent<Camera>();
        trial.chase.fieldOfView = 52;
        trial.chase.nearClipPlane = .15f;
        trial.chase.farClipPlane = 450;
        view.transform.position = new Vector3(0,5.2f,-9.8f);
        view.transform.LookAt(new Vector3(0,.74f,4.2f));
        var friction = Save(new PhysicsMaterial("Crate") {staticFriction=.73f,dynamicFriction=.52f,bounciness=0},"Crate.physicMaterial");
        trial.crates = new Rigidbody[4];
        Material wood = null;
        for (int i=0; i<4; i++)
        {
            var box = Spawn("Assets/Game Assets/Aegis77/Low Poly Wooden Crate/Prefabs/Wooden Crate.prefab");
            box.name = "Freight " + (i+1);
            var tag=box.AddComponent<CargoIdentity>();
            tag.id="freight."+(i+1);
            tag.kind=i==2?"timber.short":"timber";
            const float size = .84f;
            box.transform.localScale = new Vector3(size, i == 2 ? .60f : .73f, size) / 1.5f;
            box.transform.position = body.transform.TransformPoint(0,.906f+(i==3?0:i)*(.73f+.003f),i==3?-2.32f:-1.12f);
            Object.DestroyImmediate(box.GetComponent<MeshCollider>());
            var col = box.AddComponent<BoxCollider>();
            col.center = Vector3.up*.75f;
            col.size = Vector3.one*1.5f;
            col.sharedMaterial = friction;
            var rb = trial.crates[i] = box.GetComponent<Rigidbody>();
            rb.mass = i == 2 ? 18 : i == 1 ? 36 : 70;
            rb.isKinematic = false;
            rb.constraints = RigidbodyConstraints.None;
            rb.useGravity = true;
            rb.ResetCenterOfMass();
            rb.ResetInertiaTensor();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            foreach(var r in box.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!wood)
                {
                    wood = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name="Timber"};
                    wood.SetTexture("_BaseMap",r.sharedMaterial.mainTexture);
                    wood.SetFloat("_Smoothness",.17f);
                    wood = Save(wood,"Timber.mat");
                }
                r.sharedMaterial = wood;
            }
        }
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,Path)) throw new System.Exception("Scene save failed");
        Debug.Log("BAKED "+Path);
    }
    public static void BuildLinux()
    {
        var report = BuildPipeline.BuildPlayer(new[] {Path}, "Builds/Linux/HaulTest.x86_64",
            BuildTarget.StandaloneLinux64, BuildOptions.None);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.Exception("Linux build failed. Check the build log.");
        System.IO.File.Copy("Assets/Courier/LiberationMono-License.txt",
            "Builds/Linux/LiberationMono-License.txt", true);
        Debug.Log("BUILD OK");
    }
}
