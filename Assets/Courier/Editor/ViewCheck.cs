using System;
using static TrialCheck;
using UnityEngine;
using Courier;
using Object=UnityEngine.Object;

// Run on a batch project to catch scenery clipping and camera regressions.
public static class ViewCheck
{
    public static void Run()
    {
        Require(Application.isBatchMode,"Run ViewCheck on a batch project copy.");
        var trial = OpenTrial();
        var valley=GameObject.Find(Roadside.Root).transform;
        Require(valley && RenderSettings.sun.shadows==LightShadows.Soft,"Missing roadside or soft light.");
        var cam=trial.chase.transform;
        var car=trial.driver.vehicleRB.transform;
        var look=new DriveLook();
        Physics.SyncTransforms();
        int rocks=0, gravel=0;
        foreach(var mesh in valley.GetComponentsInChildren<MeshFilter>())
        {
            if(!mesh.name.StartsWith("Rock_",StringComparison.Ordinal)) continue;
            var solid=mesh.GetComponent<MeshCollider>();
            Require(solid && solid.enabled && !solid.isTrigger && solid.sharedMesh==mesh.sharedMesh,
                $"Missing rock collider on {mesh.name}");
            rocks++;
            if(solid.bounds.size.y<=.38f) gravel++;
        }
        Require(gravel>0,"No solid gravel on the roadside.");
        Debug.Log($"VIEW solid rocks={rocks} incl. {gravel} below 38 cm.");
        int checks=0;
        for(float s=0;s<TestTrack.Length;s+=.5f)
        {
            var center=TestTrack.Center(s);
            foreach(var item in Physics.OverlapSphere(center,6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                Require(!item.transform.IsChildOf(valley),$"Roadside obstructs shoulder at {s} m, {item.name}");
            checks++;
        }
        Debug.Log($"VIEW clear radius=6m samples={checks} colliders={valley.GetComponentsInChildren<Collider>().Length}");
        car.position=Vector3.up*60;
        foreach(int fps in new[]{30,60,120})
        {
            float dt=1f/fps;
            foreach(float yaw in new[]{-179f,-91f,67f,179f,316f})
            {
                look.Reset();
                look.Follow(cam,car,0,60,new Vector2(yaw,10),dt);
                // Turn underneath the free camera, and then stop moving the mouse.
                for(int i=0;i<fps*3;i++)
                    look.Follow(cam,car,33,60,Vector2.zero,dt);
                Require(Mathf.Abs(Mathf.DeltaAngle(cam.eulerAngles.y,yaw))<.05f,"Early return or view follows steering.");
                float gap=Mathf.Abs(Mathf.DeltaAngle(cam.eulerAngles.y,33));
                for(int i=0;i<fps*2;i++)
                {
                    look.Follow(cam,car,33,60,Vector2.zero,dt);
                    float next=Mathf.Abs(Mathf.DeltaAngle(cam.eulerAngles.y,33));
                    Require(next<=gap+.001f && gap-next<185*dt,"Free look turned the wrong way or snapped.");
                    gap=next;
                }
                var point=car.position-Quaternion.Euler(0,33,0)*Vector3.forward*9.8f+Vector3.up*5.2f;
                Require(gap<.01f && (point-cam.position).magnitude<.001f,"Original chase pose changed.");
            }
        }
        look.Reset();
        look.Follow(cam,car,0,60,new Vector2(90,0),1f/60);
        for(int i=0;i<360;i++) look.Follow(cam,car,0,60,Vector2.zero,1f/60,true);
        Require(cam.position.y>67 && cam.position.x< -7,"Winch view lost the cable.");
        for(int i=0;i<65;i++) look.Follow(cam,car,0,60,Vector2.zero,1f/60);
        Require(Mathf.Abs(Mathf.DeltaAngle(cam.eulerAngles.y,90))<.01f,"Lost aim between winch pulls.");
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position=car.position+new Vector3(0,3,-6.2f);
        wall.transform.localScale=new Vector3(4,8,1);
        Physics.SyncTransforms();
        look.Reset();
        look.Follow(cam,car,0,60,Vector2.zero,1f/60);
        Require(cam.position.z> -5.5f && cam.position.z< -4,"Chase camera failed to clear obstacle.");
        Object.DestroyImmediate(wall);
        look.Follow(cam,car,0,60,Vector2.zero,1f/60);
        Require(cam.position.z> -6.5f,"Camera snapped back from occlusion.");
        for(int i=0;i<150;i++) look.Follow(cam,car,0,60,Vector2.zero,1f/60);
        Require(Mathf.Abs(cam.position.z+9.8f)<.001f,"Camera stuck after occlusion.");
        Debug.Log("VIEW OK 15 free-look turns at 30/60/120 Hz, 3s wait, eased return, winch framing and obstruction recovery.");
    }
}
