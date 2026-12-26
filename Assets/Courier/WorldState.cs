using System;
using System.Collections.Generic;
using UnityEngine;

namespace Courier
{
    // Data only. World-space metres, degrees for look, velocities in m/s and rad/s.
    // IDs belong to the course or content, never to an instantiated Unity object.
    [Serializable]
    public sealed class WorldState
    {
        public int version=1;
        public string worldId="haul-test";
        public int loadPreset;
        public PlayerState player=new();
        public TruckState truck=new();
        public ClimateState climate=new();
        public List<CargoState> cargo=new();

        public WorldState(int preset)
        {
            loadPreset=preset;
        }
    }

    [Serializable]
    public sealed class PlayerState
    {
        // Feet on foot, vehicle origin while seated. Blank references mean none.
        public Vector3 position;
        public float yaw, pitch, verticalSpeed;
        public string vehicleId="", heldCargoId="", journalSelection="";
        public bool grounded, holdToCarry;
        public float holdDistance;
        public Vector3 localGrip;
        public Quaternion gripRotation=Quaternion.identity;
        public List<string> journalUnlocks=new();

        public bool UnlockEntry(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || journalUnlocks.Contains(id)) return false;
            journalUnlocks.Add(id);
            return true;
        }
    }

    [Serializable]
    public class BodyState
    {
        public string id;
        public Vector3 position, velocity, angularVelocity;
        public Quaternion rotation=Quaternion.identity;

        public void Observe(Rigidbody body)
        {
            position=body.position;
            rotation=body.rotation;
            velocity=body.linearVelocity;
            angularVelocity=body.angularVelocity;
        }
    }

    [Serializable]
    public sealed class TruckState : BodyState
    {
        public bool engineOn;
        public int gear;
        public TruckState() { id="truck.07"; }
    }

    [Serializable]
    public sealed class CargoState : BodyState
    {
        public string kind;
        public bool active;
    }
}
