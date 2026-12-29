using System.Collections.Generic;
using UnityEngine;

namespace Courier
{
    // The grip applies forces to a live body. Releasing simply stops the forces.
    public sealed class CargoHands : MonoBehaviour
    {
        const float Reach = 4.7f;
        // Edit-mode physics probes register live bodies without a WorldState.
        readonly Dictionary<Rigidbody,CargoState> cargo = new();
        internal Dictionary<Rigidbody,CargoState>.KeyCollection Bodies => cargo.Keys;
        Transform eye, bed;
        Rigidbody truck;
        public bool OverTruck { get; private set; }
        public bool OverBody { get; private set; }
        public bool NearBody { get; private set; }
        Rigidbody hovered;
        Rigidbody held;
        Vector3 localGrip;
        Quaternion desired;
        float distance, previousYaw, blockedTime;
        public bool Holding => held != null;
        public bool CanAct { get; private set; }
        public string Prompt { get; private set; } = "";
        public float Mass => held ? held.mass : 0;
        public float Distance => distance;
        public Vector3 Grip => held ? held.transform.TransformPoint(localGrip) : Vector3.zero;
        public Vector3 Target => eye.position + eye.forward * distance;

        public void Setup(HaulTrial trial)
        {
            truck = trial.driver.vehicleRB;
            bed = truck.transform;
            eye = trial.chase.transform;
            void Register(Rigidbody body)
            {
                if (!body || !cargo.TryAdd(body,null) || trial.State==null) return;
                var tag=body.GetComponent<CargoIdentity>();
                if (!tag || string.IsNullOrWhiteSpace(tag.id) || string.IsNullOrWhiteSpace(tag.kind) ||
                    tag.id==trial.State.truck.id || trial.State.cargo.Exists(c=>c.id==tag.id))
                    throw new System.InvalidOperationException($"Missing or duplicate cargo ID on {body.name}.");
                var data=new CargoState{id=tag.id, kind=tag.kind};
                cargo[body]=data;
                trial.State.cargo.Add(data);
            }
            foreach(var crate in trial.crates) Register(crate);
            if (trial.depot != null) foreach(var item in trial.depot) Register(item);
            for (int i = 0; i < 2; i++)
            {
                var stock = Instantiate(trial.crates[i], new Vector3(-3.4f,.01f,-1f-i), Quaternion.identity);
                stock.name = $"Timber crate {i+1}";
                var tag=stock.GetComponent<CargoIdentity>();
                if(tag) tag.id="spare.timber."+(i+1);
                Register(stock);
            }
        }

        public void Observe(PlayerState player)
        {
            player.heldCargoId="";
            foreach (var (body,data) in cargo)
            {
                if (data==null) continue;
                data.active=body && body.gameObject.activeInHierarchy;
                if (!body) continue;
                data.Observe(body);
                if (body==held) player.heldCargoId=data.id;
            }
            player.holdDistance=held?distance:0;
            player.localGrip=held?localGrip:Vector3.zero;
            player.gripRotation=held?desired:Quaternion.identity;
        }

        public bool IsHolding(Rigidbody body) => held == body;
        public static bool InsideBed(Vector3 p) => BedResistance.Contains(p);

        public int Onboard()
        {
            int count = 0;
            foreach (var box in cargo.Keys)
                if (box && box != held && box.gameObject.activeInHierarchy &&
                    InsideBed(bed.InverseTransformPoint(box.worldCenterOfMass))) count++;
            return count;
        }

        bool Movable(Rigidbody body) => body && body!=truck && !body.isKinematic;

        public void Aim(bool grab)
        {
            if (held) return;
            var ray=new Ray(eye.position,eye.forward);
            bool hitSomething=Physics.Raycast(ray,out var hit,Reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            OverTruck=hitSomething && hit.rigidbody==truck && hit.distance<=3.2f;
            OverBody=hitSomething && Movable(hit.rigidbody);
            NearBody=false;
            // A small aiming allowance at the silhouette. A centre ray must still
            // have a clear path to the actual body for the grip to engage.
            if(!OverBody && Physics.SphereCast(ray,.075f,out var near,
                hitSomething?hit.distance:Reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                NearBody=Movable(near.rigidbody) && (!hitSomething || near.distance+.025f<hit.distance);
            CanAct=OverBody && cargo.ContainsKey(hit.rigidbody);
            if (!CanAct) { Prompt=""; hovered=null; return; }
            var item=hit.rigidbody;
            if(hovered!=item) Prompt=$"{item.name}    {item.mass:0.#} kg";
            hovered=item;
            if (!grab) return;
            held = item;
            blockedTime = 0;
            localGrip = held.transform.InverseTransformPoint(hit.point);
            distance = Mathf.Clamp(hit.distance,1.1f,Reach);
            previousYaw = eye.eulerAngles.y;
            desired = held.rotation;
            held.WakeUp();
        }

        public void Adjust(float scroll, Vector2 turn, float roll)
        {
            if (!held) return;
            distance = Mathf.Clamp(distance+scroll,1.05f,Reach);
            float yaw = eye.eulerAngles.y;
            desired = Quaternion.AngleAxis(roll,eye.forward) *
                      Quaternion.AngleAxis(-turn.y,eye.right) *
                      Quaternion.AngleAxis(turn.x + Mathf.DeltaAngle(previousYaw,yaw),Vector3.up) * desired;
            previousYaw = yaw;
        }

        public void Release()
        {
            held = hovered = null;
            OverTruck=OverBody=NearBody=false;
            Prompt = "";
            CanAct = false;
        }

        void FixedUpdate()
        {
            if (!held) return;
            // Fixed spring stiffness makes a heavy load respond later. Implicit damping
            // stabilizes small props even at the default 50 Hz simulation rate.
            float dt = Time.fixedDeltaTime;
            float m = held.mass;
            var center = held.worldCenterOfMass;
            Vector3 arm = held.rotation * Vector3.Scale(localGrip,held.transform.lossyScale) - (center-held.position);
            Vector3 gap = Target - (center + arm);
            // A quick turn can outrun the load. Break the grip only after sustained obstruction.
            blockedTime = gap.sqrMagnitude > 12.25f ? blockedTime + dt : 0;
            if (blockedTime > .48f || (center - eye.position).sqrMagnitude > 49f) { Release(); return; }
            const float stiffness = 7200;
            float damping = 1.64f * Mathf.Sqrt(m*stiffness);
            var velocity = held.linearVelocity + .25f*Vector3.Cross(held.angularVelocity,arm);
            float resistance = damping + stiffness*dt;
            var pull = (stiffness*gap - resistance*velocity) / (1 + dt*resistance/m);
            // Partially support weight, leaving a visible sag proportional to load.
            var force = Vector3.ClampMagnitude(pull,Mathf.Min(2500,m*75)) - .70f*m*Physics.gravity;
            held.AddForce(force, ForceMode.Force);

            // Off-centre grip gives the load a pendulum response. Restore orientation
            // with a damped torque in the body's principal axes, never a pose write.
            var error = desired * Quaternion.Inverse(held.rotation);
            error.ToAngleAxis(out float angle,out Vector3 axis);
            if (angle > 180) angle -= 360;
            var inertiaFrame = held.rotation * held.inertiaTensorRotation;
            var inv = Quaternion.Inverse(inertiaFrame);
            var inertia = held.inertiaTensor;
            float rate = Mathf.Clamp(16 * Mathf.Sqrt(25/m),7,23);
            var alpha = (axis*(angle*Mathf.Deg2Rad*rate*rate) - held.angularVelocity*(1.65f*rate))
                        / (1 + dt*rate*(1.65f+rate*dt));
            var torque = inertiaFrame * Vector3.Scale(inertia,inv*alpha);
            held.AddTorque(Vector3.ClampMagnitude(torque + Vector3.Cross(arm,pull)*.19f,550),ForceMode.Force);
        }
    }
}
