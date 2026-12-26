using System;
using System.Collections.Generic;
using System.Linq;
using Courier;
using UnityEditor.SceneManagement;
using UnityEngine;

// In-memory data contract checks for a batch copy. Never reads or writes a save file.
public static class StateCheck
{
    static void Require(bool condition,string message)
    {
        if(!condition) throw new InvalidOperationException(message);
    }

    static T Copy<T>(T data)
    {
        var json=JsonUtility.ToJson(data);
        Require(!json.Contains("instanceID"),"Unity object reference in "+typeof(T).Name);
        return JsonUtility.FromJson<T>(json);
    }

    public static void Run()
    {
        Require(Application.isBatchMode,"Use StateCheck in a batch project copy.");
        EditorSceneManager.OpenScene("Assets/Scenes/HaulTest.unity");
        var trial=UnityEngine.Object.FindAnyObjectByType<HaulTrial>();
        var world=new WorldState(trial.crates.Length);
        world.truck.Observe(trial.driver.vehicleRB);
        var ids=new HashSet<string>{world.truck.id};
        foreach(var body in trial.crates.Concat(trial.depot))
        {
            var tag=body.GetComponent<CargoIdentity>();
            Require(tag && !string.IsNullOrWhiteSpace(tag.id) && !string.IsNullOrWhiteSpace(tag.kind)
                && ids.Add(tag.id),"Missing or duplicate cargo identity on "+body.name);
            var cargo=new CargoState{id=tag.id,kind=tag.kind,active=true};
            cargo.Observe(body);
            world.cargo.Add(cargo);
        }
        var entries=JournalEntry.LoadAll();
        var available=new HashSet<string>();
        foreach(var entry in entries)
        {
            Require(!string.IsNullOrWhiteSpace(entry.id) && available.Add(entry.id),"Invalid journal ID on "+entry.name);
            if(entry.unlockedAtStart) world.player.UnlockEntry(entry.id);
        }
        Require(world.player.journalUnlocks.Count>0,"Expected starter journal entries.");
        var selected=world.player.journalUnlocks[0];
        world.player.journalSelection=selected;
        world.player.position=new Vector3(13.25f,1,-22.5f);
        world.player.yaw=72;
        world.player.pitch=-6;
        world.player.heldCargoId=world.cargo[0].id;
        world.player.localGrip=Vector3.back;
        world.player.holdDistance=2.35f;
        world.cargo[0].velocity=new Vector3(0,.5f,1);
        var result=Copy(world);
        Require(result.version==world.version && result.worldId==world.worldId &&
            result.loadPreset==world.loadPreset && result.truck.id==world.truck.id &&
            result.truck.position==world.truck.position && result.cargo.Count==world.cargo.Count &&
            result.cargo[0].id==result.player.heldCargoId && result.cargo[0].velocity==world.cargo[0].velocity &&
            result.player.localGrip==world.player.localGrip && result.player.holdDistance==world.player.holdDistance &&
            result.player.position==world.player.position && result.player.yaw==72 && result.player.pitch==-6,
            "World data changed in transit.");
        Require(result.player.journalSelection==selected && result.player.journalUnlocks.SequenceEqual(world.player.journalUnlocks)
            && !result.player.UnlockEntry(selected) && !result.player.UnlockEntry(""),"Journal data changed in transit.");
        var prefs=new CourierOptions{dithering=3,postProcessing=false,pixelHeight=256};
        var keys=new CourierBindings(null,prefs.controls);
        Require(keys.Change(Bind.Vehicle,false,"g",out _),"Cannot change enter key.");
        var prefsCopy=Copy(prefs);
        var restored=new CourierBindings(null,prefsCopy.controls);
        Require(prefsCopy.pixelHeight==256 && prefsCopy.dithering==3 && !prefsCopy.postProcessing && restored.Path(Bind.Vehicle,false)=="g" &&
            restored.Path(Bind.Left,true)==null && restored.Path(Bind.Cycle,false)==null,"Preferences changed in transit.");
        Require(PixelGrid.Size(1920,1080,256)==new Vector2Int(456,256) &&
            PixelGrid.Size(1280,720,360)==new Vector2Int(640,360) &&
            PixelGrid.Size(1600,900,0)==new Vector2Int(1600,900) &&
            PixelGrid.Step(1280,720,648,1)==0 && PixelGrid.Step(1280,720,0,-1)==648,
            "Invalid pixel target or display-size wrap.");
        restored.Defaults();
        Require(keys.Path(Bind.Vehicle,false)=="g" && restored.Path(Bind.Vehicle,false)=="f","Shared binding objects across copies.");
        Debug.Log($"STATE OK v{result.version} {result.worldId} authored cargo={world.cargo.Count} journal={available.Count} bindings={prefsCopy.controls.Count}");
    }
}
