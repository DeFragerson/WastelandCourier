using UnityEngine;

namespace Courier
{
    public sealed partial class Career
    {
        public bool Pulling { get; private set; }
        public float Heat { get; private set; }
        public bool Tripped { get; private set; }
        public float CableLength => (anchor-Hook).magnitude;
        public string Hitch => hookZ<0?"rear":"front";
        Vector3 Hook => Truck.transform.TransformPoint(0,hookZ>0?.57f:.36f,hookZ);
        Vector3 anchor;
        float hookZ;
        Transform rope, stake;
        Material braid;
        readonly RaycastHit[] casts=new RaycastHit[24];

        // The winch can bite into a solid object, or drive a spade into the
        // ground. Both ends of the line stay in the world during the pull.
        void InitWinch()
        {
            braid=new Material(Resources.Load<Shader>("ClaySurface")) {name="Winch tape",hideFlags=HideFlags.DontSave};
            braid.SetColor("_BaseColor",new Color32(255,164,40,255));
            braid.SetFloat("_Bulb",.55f);
            rope=NewLine("Cable");
            stake=NewLine("Anchor");
            stake.localScale=new Vector3(.23f,.45f,.23f);
        }

        Transform NewLine(string label,PrimitiveType type=PrimitiveType.Cylinder)
        {
            var shape=GameObject.CreatePrimitive(type);
            shape.name=label;
            shape.transform.SetParent(world,false);
            var col=shape.GetComponent<Collider>();
            col.enabled=false;
            Destroy(col);
            shape.GetComponent<MeshRenderer>().sharedMaterial=braid;
            shape.SetActive(false);
            return shape.transform;
        }

        void OnDestroy()
        {
            if(braid) Destroy(braid);
        }

        internal void EndWinch()
        {
            if(OnVan) saveTime=Mathf.Min(saveTime,Time.time+1);
            pullingVan=-1;
            Pulling=false;
            attached=-1;
            Strain=0;
            if(rope) rope.gameObject.SetActive(false);
            if(stake) stake.gameObject.SetActive(false);
            if(Rig) Rig.SetEffects(false,exposure);
        }

        void Fire()
        {
            if(!Data.Own(Winch)) { Deny("fit a ground winch at a workshop"); return; }
            if(Tripped) { Deny("winch cooling"); return; }
            if(Truck.linearVelocity.sqrMagnitude>8*8) { Deny("below 29 km/h to anchor"); return; }
            Vector3 view=Vector3.ProjectOnPlane(Game.WinchAim,Vector3.up).normalized;
            hookZ=Vector3.Dot(Truck.transform.forward,view)>=0 ? 2.82f : -3.96f;
            if(CanHook()) { AttachSafe(); return; }
            if(TryVan()) return;
            var p=Hook;
            float distance=23;
            var origin=p+Vector3.up*.63f;
            var target=origin+view*distance;
            target.y=Landscape.Height(target.x,target.z)+.52f;
            int count=Physics.RaycastNonAlloc(origin,view,casts,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var hit=casts[i];
                if(hit.rigidbody || hit.collider is CharacterController || hit.distance>=distance || hit.distance<.25f) continue;
                target=hit.point;
                distance=hit.distance;
            }
            if(distance<1.6f || !Inside(Basin.XZ(target))) { Deny("no purchase  /  aim another way"); return; }
            anchor=target;
            stake.position=anchor;
            rope.gameObject.SetActive(true);
            stake.gameObject.SetActive(true);
            Pulling=true;
            Rig.Chime("accept");
        }

        void TickWinch()
        {
            FieldSurvey();
            CheckVans();
            if(Pulling && (Foot.Walking || !Game.Keys.Held(Bind.Winch))) EndWinch();
            Collecting();
            if(!Foot.Walking && Game.Keys.Pressed(Bind.Winch)) Fire();
            if(Pulling)
            {
                var length=CableLength;
                if(!OnDoor && !OnVan && (length<1.7f || length>30f)) EndWinch();
                Heat=Mathf.Min(1,Heat+Time.deltaTime*(tuned?.072f:.107f));
                if(Heat>=1)
                {
                    Tripped=true;
                    EndWinch();
                    Notify("winch trip  /  let it cool","warning");
                }
            }
            else
            {
                Heat=Mathf.Max(0,Heat-Time.deltaTime*(tuned?.22f:.145f));
                if(Heat<.28f) Tripped=false;
            }
            Rig.SetEffects(Pulling,exposure,OnDoor || OnVan);
        }

        void LateUpdate()
        {
            DrawTape();
            if(!Pulling) return;
            var delta=anchor-Hook;
            rope.position=anchor-delta*.5f;
            rope.rotation=Quaternion.FromToRotation(Vector3.up,delta);
            rope.localScale=new Vector3(.065f,delta.magnitude*.5f,.065f);
        }

        public struct Disturbance
        {
            public Vector3 point;
            public Transform debris;
            public int kind;
            public string Name => kind switch {0=>"updraft",1=>"magnet",_=>"crosswind"};
        }

        public Disturbance[] Fields { get; private set; }
        public int ClosestField { get; private set; }
        public float Surge { get; private set; }
        float exposure, fieldForce;

        void CreateDisturbances(OutpostLife shop)
        {
            var random=new System.Random(Data.seed);
            var weather=new DriftLight(world,Data.seed);
            int[] segments={25,31,36,42,45,47,49,50,52,54,55,56};
            Fields=new Disturbance[segments.Length];
            for(int i=0;i<segments.Length;i++)
            {
                var road=Basin.Roads[segments[i]];
                // Give parked photographers a clear view of the broken
                // viaduct. Keep the same number of seed draws for every field.
                float u=(float)random.NextDouble();
                var p=road.At(road.Length*(.27f+.46f*u));
                if(NearLookout(p)) p=road.At(road.Length*(.27f+.16f*u));
                var pos=new Vector3(p.x,Landscape.Height(p.x,p.y)+2.25f,p.y);
                int kind=(i+Data.seed%3)%3;
                var drift=Yard.Salvage(shop,world,i,pos,kind);
                weather.Cloud(pos,kind);
                Fields[i]=new Disturbance {point=pos,debris=drift.transform,kind=kind};
            }
        }

        void FieldSurvey()
        {
            var here=Here;
            float distance=float.MaxValue;
            for(int i=0;i<Fields.Length;i++)
            {
                var spot=Fields[i];
                float sq=(Basin.XZ(spot.point)-here).sqrMagnitude;
                if(sq<distance) { distance=sq; ClosestField=i; }
                if(sq>380*380) continue;
                float power=DriftLight.Pulse(spot.point);
                var rot=Quaternion.Euler(7*Mathf.Sin(Time.time*.72f+i),i*30+Time.time*(9+3*spot.kind),5);
                float height=(power-.5f)*2+Mathf.Sin(i+Time.time*2)*.52f;
                spot.debris.SetPositionAndRotation(spot.point+Vector3.up*height,rot);
            }
            var field=Fields[ClosestField];
            float range=Mathf.Sqrt(distance);
            Surge=DriftLight.Pulse(field.point);
            exposure=Mathf.InverseLerp(79,10,range)*(.36f+.64f*Surge);
            fieldForce=Mathf.InverseLerp(30,7,range)*Surge*(Data.Own(Shield)?.18f:1);
            if(!InField && exposure>0) Broadcast("static  /  "+field.Name+" ahead   /   keep your load low");
            InField=exposure>0;
            if(range<22 && (Data.encounters & 1<<ClosestField)==0)
            {
                Data.encounters|=1<<ClosestField;
                Game.State.player.UnlockEntry("field."+field.kind);
                Post("trace / "+field.Name,35);
                Notify("trace recorded   /   +35 sc","cache");
                saveTime=Mathf.Min(saveTime,Time.time+4);
            }
        }

        void FixedUpdate()
        {
            if(!Truck) return;
            Tension();
            Swing();
            if(Foot.Walking) return;
            if(OnVan) PullVan();
            else if(Pulling && !OnDoor)
            {
                var point=Hook;
                var line=(anchor-point).normalized;
                float speed=Vector3.Dot(Truck.GetPointVelocity(point),line);
                // Ease off as the drum reaches winding speed. Apply tension at
                // the hitch, so a sideways pull can actually turn the truck.
                float pull=Mathf.Clamp((5.1f-speed)*3.5f,0,11);
                line.y=Mathf.Clamp(line.y+.21f,.1f,.53f);
                Truck.AddForceAtPosition(line*pull*Truck.mass,point);
                if(Truck.transform.up.y<.5f)
                {
                    var lever=Vector3.Cross(Truck.transform.up,Vector3.up);
                    if(lever.sqrMagnitude<.08f) lever=Truck.transform.forward;
                    Truck.AddTorque(lever.normalized*9,ForceMode.Acceleration);
                }
            }
            if(fieldForce<=0) return;
            var field=Fields[ClosestField];
            Vector3 force=field.kind switch {
                0=>Vector3.up*5.6f,
                1=>Vector3.ProjectOnPlane(field.point-Truck.position,Vector3.up).normalized*3.4f,
                _=>new Vector3(2.3f,.8f,1.4f)*(1+.35f*Mathf.Sin(Time.time*4))
            };
            Truck.AddForce(force*fieldForce,ForceMode.Acceleration);
            for(int i=0;i<(Data.load?.count??0);i++)
            {
                var box=Game.crates[i];
                if((box.position-field.point).sqrMagnitude<900)
                    box.AddForce(force*(fieldForce*1.25f),ForceMode.Acceleration);
            }
        }
    }
}
