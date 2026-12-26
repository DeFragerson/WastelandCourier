using UnityEngine;

namespace Courier
{
    // Keep the chase heading running under the free camera. Steering remains
    // independent while looking around, including the pause before returning.
    public sealed class DriveLook
    {
        const float Wait = 3f, ReturnTime = 1.55f;
        readonly RaycastHit[] hits = new RaycastHit[32];
        bool free;
        float yaw, pitch, quiet, returnYaw, returnPitch;
        float clearance = 1f;

        public void Reset()
        {
            free = false;
            pitch = 0;
            clearance = 1f;
        }

        public void Follow(Transform camera, Transform body, float heading, float height, Vector2 look, float dt)
        {
            if (look.sqrMagnitude > 0)
            {
                if (!free) yaw = heading;
                free = true;
                quiet = 0;
                yaw = Mathf.Repeat(yaw + look.x, 360);
                pitch = Mathf.Clamp(pitch - look.y, -23, 48);
            }
            else if (free)
            {
                if (quiet < Wait && quiet + dt >= Wait)
                {
                    returnYaw = Mathf.DeltaAngle(heading, yaw);
                    returnPitch = pitch;
                }
                quiet += dt;
                if (quiet >= Wait)
                {
                    float t = (quiet - Wait) / ReturnTime;
                    float weight = Mathf.SmoothStep(1, 0, t);
                    yaw = heading + returnYaw * weight;
                    pitch = returnPitch * weight;
                    if (t >= 1) free = false;
                }
            }

            var rotation = Quaternion.Euler(0, free ? yaw : heading, 0);
            var forward = rotation * Vector3.forward;
            var pivot = new Vector3(body.position.x, height, body.position.z);
            var position = pivot - forward * 9.8f + Vector3.up * 5.2f;
            var aim = pivot + forward * 4.2f + Vector3.up * .74f;
            // Rotate vertically around the point on the original sightline above
            // the truck centre. Zero pitch leaves both stock endpoints intact.
            var centre = Vector3.Lerp(position, aim, 9.8f / 14f);
            if (pitch != 0)
            {
                var tilt = Quaternion.AngleAxis(pitch, rotation * Vector3.right);
                position = centre + tilt * (position - centre);
                aim = centre + tilt * (aim - centre);
            }

            var arm = position - centre;
            float limit = ClearFraction(centre, arm, body);
            // Pull in immediately at a wall, then extend gradually once it clears.
            clearance = Mathf.Min(limit, Mathf.Lerp(clearance, 1f, 1f - Mathf.Exp(-5f * dt)));
            if (limit == 1f && clearance > .999f) clearance = 1f;
            if (clearance < 1f)
            {
                arm *= clearance;
                if (clearance < .52f)
                {
                    // A nearby bank can otherwise put the camera in the cab.
                    arm.y += 4f * (1f - clearance / .52f);
                    arm *= ClearFraction(centre, arm, body);
                    aim = centre;
                }
                position = centre + arm;
            }
            camera.position = position;
            camera.LookAt(aim);
        }

        float ClearFraction(Vector3 origin, Vector3 arm, Transform body)
        {
            float length = arm.magnitude;
            int count = Physics.SphereCastNonAlloc(origin, .32f, arm / length, hits, length,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = length;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.rigidbody || hit.collider is CharacterController || hit.transform.IsChildOf(body)) continue;
                nearest = Mathf.Min(nearest, Mathf.Max(.1f, hit.distance - .06f));
            }
            return nearest / length;
        }
    }
}
