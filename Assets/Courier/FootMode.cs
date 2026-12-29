using UnityEngine;
using UnityEngine.InputSystem;

namespace Courier
{
    // The vehicle and pedestrian share a single active camera and audio listener.
    public sealed class FootMode : MonoBehaviour
    {
        HaulTrial trial;
        Rigidbody truck;
        RigidbodyConstraints free;
        CharacterController walker;
        Camera view;
        const float Gravity = 21f, JumpHeight = .98f;
        public const float WalkFov=68;
        float driveFov, yaw, pitch, verticalSpeed, jumpBuffer, groundGrace;
        Vector3 stride;
        bool captured, momentary, menuOpen = true, focused = true;
        int ignoreThrough;
        public Vector2 DriveDelta { get; private set; }
        public bool Walking => walker && walker.enabled;
        public CargoHands Hands { get; private set; }
        public bool ShowInteraction => Walking && captured && !Hands.Holding &&
            (Hands.OverTruck || Hands.OverBody || Hands.NearBody);

        public void Observe(PlayerState player)
        {
            bool walking = Walking;
            player.vehicleId=walking?"":trial.State.truck.id;
            player.position=walking?walker.transform.position:truck.position;
            player.yaw=walking?Mathf.Repeat(yaw,360):truck.rotation.eulerAngles.y;
            player.pitch=walking?pitch:0;
            player.grounded=walking && walker.isGrounded;
            player.verticalSpeed=walking?verticalSpeed:0;
            Hands.Observe(player);
            player.holdToCarry=Hands.Holding && momentary;
        }

        public bool CanEnter
        {
            get
            {
                var pos = truck.transform.InverseTransformPoint(walker.transform.position);
                return Hands.OverTruck || (Mathf.Abs(pos.x)<2.9f && Mathf.Abs(pos.z-.18f)<2.05f && Mathf.Abs(pos.y)<1.6f);
            }
        }

        public void Setup(HaulTrial world)
        {
            trial = world;
            truck = world.driver.vehicleRB;
            view = world.chase;
            driveFov = view.fieldOfView;
            var person = new GameObject("Courier");
            person.layer = LayerMask.NameToLayer("Ignore Raycast"); // Eye rays must clear our own capsule.
            person.SetActive(false);
            walker = person.AddComponent<CharacterController>();
            walker.height = 1.82f;
            walker.center = Vector3.up * .92f;
            walker.radius = .32f;
            walker.stepOffset = .27f;
            walker.skinWidth = .035f;
            walker.minMoveDistance = 0;
            walker.enabled = false;
            person.SetActive(true);
            Hands = gameObject.AddComponent<CargoHands>();
            Hands.Setup(world);
        }

        public void SetMenu(bool open)
        {
            if(open) trial.Run?.LowerCamera();
            // A grab released while using a menu must not drop the case
            // on resume. Keep holding it until an explicit release.
            else if(momentary && Hands.Holding &&
                (!trial.Keys.Held(Bind.Grab) || trial.Keys.Pressed(Bind.Grab))) momentary=false;
            menuOpen = open;
            Capture(focused && !open);
        }

        void Capture(bool value)
        {
            captured = value;
            DriveDelta = Vector2.zero;
            jumpBuffer = 0;
            // Discard pointer motion from menus and the lock-to-centre warp.
            ignoreThrough = Time.frameCount + 1;
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }

        void OnDisable() { if (captured) Capture(false); }
        void OnApplicationFocus(bool value)
        {
            focused = value || Application.isBatchMode;
            // A lost button-up event during an Alt-Tab must not drop a
            // fragile load. Return with a toggle grip until explicit release.
            if (!focused && Hands && Hands.Holding) momentary=false;
            Capture(focused && !menuOpen);
        }

        bool FindExit(out Vector3 feet)
        {
            foreach (float side in new float[] {-1.96f,1.96f,-2.6f,2.6f})
            {
                var origin = truck.transform.TransformPoint(side,0,.25f) + Vector3.up * 1.8f;
                if (!Physics.Raycast(origin, Vector3.down, out var hit, 3.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || hit.rigidbody || hit.normal.y < .72f) continue;
                feet = hit.point + Vector3.up * .1f;
                if (!Physics.CheckCapsule(feet + Vector3.up*.36f, feet + Vector3.up*1.51f, .34f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            }
            feet = default;
            return false;
        }

        void Exit()
        {
            if (truck.linearVelocity.sqrMagnitude > .55f*.55f || truck.angularVelocity.sqrMagnitude > .45f*.45f)
            {
                trial.Run?.Notify("stop the truck before stepping out");
                return;
            }
            if (truck.transform.up.y < .62f)
            {
                trial.Run?.Notify("right the truck or call for recovery");
                return;
            }
            if (!FindExit(out Vector3 feet))
            {
                trial.Run?.Notify("doors blocked   /   move to clear ground");
                return;
            }

            trial.Controls.DeactivateInput();
            trial.driver.enabled = false;
            free = truck.constraints;
            truck.linearVelocity = truck.angularVelocity = Vector3.zero;
            truck.constraints = RigidbodyConstraints.FreezeAll;
            foreach (var wheel in truck.GetComponentsInChildren<WheelCollider>())
            {
                wheel.motorTorque = 0;
                wheel.brakeTorque = 3500;
            }
            walker.transform.position = feet;
            walker.enabled = true;
            verticalSpeed = groundGrace = jumpBuffer = 0;
            stride = Vector3.zero;
            var look = truck.transform.TransformPoint(0,1.45f,.31f) - feet;
            yaw = Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
            pitch = 5;
            view.fieldOfView = WalkFov;
            PositionCamera();
            Hands.Aim(false);
        }

        internal void Recall()
        {
            Hands.Release();
            if (!Walking) return;
            trial.Run?.LowerCamera();
            walker.enabled = false;
            view.fieldOfView = driveFov;
            truck.constraints = free;
            foreach (var wheel in truck.GetComponentsInChildren<WheelCollider>()) wheel.brakeTorque = 0;
            truck.WakeUp();
            trial.driver.enabled = true;
            if (!menuOpen) trial.Controls.ActivateInput();
        }

        void PositionCamera()
        {
            view.transform.SetPositionAndRotation(walker.transform.position + Vector3.up*1.68f, Quaternion.Euler(pitch,yaw,0));
        }

        void Walk(Vector3 desired, bool jump, float dt)
        {
            bool grounded = walker.isGrounded;
            // A tap just before landing or just after leaving a ledge still counts.
            // Consume both windows on launch so holding jump cannot launch again.
            jumpBuffer = jump ? .11f : Mathf.Max(0, jumpBuffer - dt);
            groundGrace = grounded ? .085f : Mathf.Max(0, groundGrace - dt);
            if (jumpBuffer > 0 && groundGrace > 0)
            {
                verticalSpeed = Mathf.Sqrt(2 * Gravity * JumpHeight);
                jumpBuffer = groundGrace = 0;
            }

            stride = grounded ? desired : Vector3.MoveTowards(stride, desired, 13f * dt);
            // Integrate the arc using mean velocity. The small downwards move
            // used to follow slopes is contact pressure, not falling speed.
            float next = Mathf.Max(-25f, verticalSpeed - Gravity * dt);
            float up = grounded && verticalSpeed <= 0 ? -3f : (verticalSpeed + next) * .5f;
            var hits = walker.Move((stride + Vector3.up * up) * dt);
            bool blocked = (hits & (next > 0 ? CollisionFlags.Above : CollisionFlags.Below)) != 0;
            verticalSpeed = blocked ? 0 : next;
        }

        public void Tick()
        {
            DriveDelta = Vector2.zero;
            if (menuOpen || !focused) return;
            var keys=trial.Keys;
            var m = Mouse.current;
            var pad = Gamepad.current;
            if (keys.Pressed(Bind.Vehicle))
            {
                if (!Walking) Exit();
                else if (Hands.Holding) trial.Run?.Notify("put down the load before getting in");
                else if (CanEnter) Recall();
                else trial.Run?.Notify("move closer to the cab");
                return;
            }
            if (!captured || (!Application.isBatchMode && Cursor.lockState != CursorLockMode.Locked))
            {
                if (HaulTrial.UsingPad || (m != null && m.leftButton.wasPressedThisFrame)) Capture(true);
                return;
            }
            float dt = Mathf.Min(Time.deltaTime,.08f);
            var delta = m != null && Time.frameCount > ignoreThrough ? m.delta.ReadValue() : Vector2.zero;
            var look = delta.sqrMagnitude > .25f ? delta * .095f : Vector2.zero;
            if (pad != null)
            {
                var stick = pad.rightStick.ReadValue();
                float amount = Mathf.InverseLerp(.18f, 1f, stick.magnitude);
                look += stick.normalized * (amount * 155 * dt);
            }
            look *= HaulTrial.Sensitivity;
            if (!Walking)
            {
                DriveDelta = look;
                return;
            }
            if(trial.Run && trial.Run.LookingThroughLens) look*=view.fieldOfView/WalkFov;
            bool rotating=Hands.Holding && keys.Held(Bind.Rotate);
            Vector2 turn = rotating ? look*1.6f : Vector2.zero;
            if (rotating) look = Vector2.zero;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -82, 84);
            var move = pad != null ? pad.leftStick.ReadValue() : Vector2.zero;
            move+=new Vector2((keys.Held(Bind.StrafeRight)?1:0)-(keys.Held(Bind.StrafeLeft)?1:0),
                              (keys.Held(Bind.Forward)?1:0)-(keys.Held(Bind.Backward)?1:0));
            move = Vector2.ClampMagnitude(move,1);
            var velocity = Quaternion.Euler(0,yaw,0) * new Vector3(move.x,0,move.y);
            velocity *= Hands.Holding ? Mathf.Lerp(3.85f,1.85f,Mathf.Clamp01(Hands.Mass/110)) : 4.15f;
            Walk(velocity,keys.Pressed(Bind.Jump),dt);
            PositionCamera();
            if(trial.Run && trial.Run.FramePhoto(dt)) return;
            bool press = keys.Pressed(Bind.Grab);
            bool down = keys.Held(Bind.Grab);
            bool toggle = keys.Pressed(Bind.Toggle);
            if (!Hands.Holding)
            {
                Hands.Aim(press || toggle);
                momentary = press;
            }
            else if (toggle || (momentary ? !down : press)) Hands.Release();
            if (Hands.Holding)
            {
                float zoom=keys.ReachStep(Bind.Farther,dt)-keys.ReachStep(Bind.Closer,dt);
                float roll=keys.Held(Bind.Roll)?110*dt:0;
                Hands.Adjust(zoom,turn,roll);
            }
        }
    }
}
