using UnityEngine;

namespace Courier
{
    // A truck-local volume, with no joints, parenting or positional tethers.
    [DisallowMultipleComponent, RequireComponent(typeof(Rigidbody))]
    public sealed class BedResistance : MonoBehaviour
    {
        public static readonly Vector3 Middle = new(0, 2.825f, -2.05f);
        public static readonly Vector3 Half = new(1.15f, 1.975f, 1.73f);
        // Scale the final correction so 15% means 15% of the original impulse,
        // including when a large impact reaches the acceleration limit.
        [Range(0,100), Tooltip("Percent of the full bed damping impulse. Held items are always free.")]
        public float strengthPercent=15;
        public float Strength => Mathf.Clamp01(strengthPercent/100f);
        public float horizontal=70, angular=42, upward=32;
        readonly Collider[] hits = new Collider[96];
        readonly Rigidbody[] handled = new Rigidbody[96];
        Rigidbody truck;
        CargoHands hands;

        public static BedResistance Bind(Rigidbody body, CargoHands grip)
        {
            if (!body.TryGetComponent<BedResistance>(out var bed))
                bed = body.gameObject.AddComponent<BedResistance>();
            bed.truck = body;
            bed.hands = grip;
            return bed;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            var previous=Gizmos.matrix;
            var color=Gizmos.color;
            Gizmos.matrix=Matrix4x4.TRS(transform.position,transform.rotation,Vector3.one);
            Gizmos.color=new Color(.34f,.87f,.47f,.64f);
            Gizmos.DrawWireCube(Middle,2*Half);
            Gizmos.matrix=previous;
            Gizmos.color=color;
        }
#endif

        public static bool Contains(Vector3 p)
        {
            var d = p-Middle;
            return Mathf.Abs(d.x)<Half.x && Mathf.Abs(d.y)<Half.y && Mathf.Abs(d.z)<Half.z;
        }

        void FixedUpdate() => Apply(Time.fixedDeltaTime);

        public void Apply(float dt)
        {
            float strength = Strength;
            if (!truck || strength <= 0) return;
            var q = truck.rotation;
            var inverse = Quaternion.Inverse(q);
            int count = Physics.OverlapBoxNonAlloc(truck.position+q*Middle, Half, hits, q,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            int used = 0;
            for (int i=0;i<count;i++)
            {
                var load = hits[i].attachedRigidbody;
                if (!load || load == truck || load.isKinematic || load.IsSleeping() ||
                    (hands && hands.IsHolding(load))) continue;
                var center = load.worldCenterOfMass;
                if (!Contains(inverse*(center-truck.position))) continue;
                if (System.Array.IndexOf(handled,load,0,used)>=0) continue;
                handled[used++]=load;

                // A turn changes velocity across the deck. Measure at this load, not the cab.
                Vector3 slip = inverse*(load.linearVelocity - truck.GetPointVelocity(center));
                float lateral = 1-Mathf.Exp(-horizontal*dt);
                float lift = 1-Mathf.Exp(-(slip.y>0 ? upward : 3)*dt);
                var drag = new Vector3(slip.x*lateral,slip.y*lift,slip.z*lateral);
                load.AddForce(q * -Vector3.ClampMagnitude(drag,32*dt) * strength,ForceMode.VelocityChange);
                var spin = load.angularVelocity-truck.angularVelocity;
                load.AddTorque(-spin*(1-Mathf.Exp(-angular*dt))*strength,ForceMode.VelocityChange);
            }
        }
    }
}
