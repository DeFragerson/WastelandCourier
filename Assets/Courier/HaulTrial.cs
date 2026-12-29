using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Ezereal;

namespace Courier
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HaulTrial : MonoBehaviour
    {
        public EzerealCarController driver;
        public Rigidbody[] crates, depot;
        public Camera chase;
        public WorldState State { get; private set; }
        public JournalEntry[] Journal { get; private set; }
        public Career Run { get; private set; }
        static Waybill pending;
        static int preset;
        // Only a course restart carries these across the next scene load.
        static (PlayerState player, ClimateState climate, bool cheats) restart;
        public static CourierOptions Options { get; private set; }
        public static float Sensitivity => Options.lookSensitivity;
        public CourierBindings Keys { get; private set; }
        public WeatherSystem Weather { get; private set; }
        public static bool UsingPad { get; private set; }
        int originalFrameRate, originalSync, worldMask;
        CameraClearFlags clearFlags;
        Color clearColor;
        CourierGrade grade;
        Rigidbody truck;
        internal PlayerInput Controls { get; private set; }
        float heading, height, idle;
        readonly DriveLook driveLook = new();
        internal Vector3 WinchAim=>driveLook.Bearing(chase.transform);
        FootMode foot;
        CourierMenu menu;
        bool inCab;
        bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDefaults()
        {
            preset = 4;
            restart = default;
            pending=null;
            Options=null;
            UsingPad = false;
        }

        void Awake()
        {
            if(Options==null)
            {
                Options=Records.Options();
                if(Options==null) Options=CourierOptions.FromDisplay();
                else if(Options.width>=640 && Options.height>=360 && Options.width<=16384 && Options.height<=8192)
                    Options.SetDisplay();
            }
            var service=pending;
            pending=null;
            State=new WorldState(preset);
            Journal=JournalEntry.LoadAll();
            if(service!=null)
            {
                State.worldId="hush";
                if(service.world!=null)
                {
                    State.climate=service.world.climate;
                    State.player.journalUnlocks.AddRange(service.world.player.journalUnlocks);
                    State.player.journalSelection=service.world.player.journalSelection;
                }
            }
            if (restart.player!=null)
            {
                State.player.journalUnlocks.AddRange(restart.player.journalUnlocks);
                State.player.journalSelection=restart.player.journalSelection;
                State.climate=restart.climate ?? State.climate;
            }
            truck = driver.vehicleRB;
            Controls = driver.GetComponent<PlayerInput>();
            Keys=new CourierBindings(Controls,Options.controls);
            worldMask=chase.cullingMask;
            clearFlags=chase.clearFlags;
            clearColor=chase.backgroundColor;
            Weather=gameObject.AddComponent<WeatherSystem>();
            Weather.Setup(State.climate,truck,Resources.Load<SkyProfile>("Valley"));
            grade=gameObject.AddComponent<CourierGrade>();
            foot = gameObject.AddComponent<FootMode>();
            foot.Setup(this);
            BedResistance.Bind(truck,foot.Hands);
            for (int i=0; i<crates.Length; i++) crates[i].gameObject.SetActive(i<preset);
            if(service!=null)
            {
                Run=gameObject.AddComponent<Career>();
                Run.Setup(this,foot,service);
                Journal=FieldNotes.Expand(Journal,Run);
            }
            if(restart.player==null)
                foreach(var entry in Journal)
                    if(entry.unlockedAtStart) State.player.UnlockEntry(entry.id);
            gameObject.AddComponent<SurfaceFinish>();
            if(Run) Run.Coat(service.paint);
            ResetChase();
            menu = new CourierMenu(this,foot,restart.player!=null || Run,restart.cheats);
            restart = default;
        }

        void Start()
        {
            started = true;
            originalFrameRate=Application.targetFrameRate;
            originalSync=QualitySettings.vSyncCount;
            AudioListener.volume=Options.volume;
            Controls.DeactivateInput();
            Keys.Apply();
            Freeze(menu.Open);
            LateUpdate();
            if(Run && Run.Fresh) Run.Save();
        }

        // The truck origin sits near the axles. A rollover lifts that
        // point above the roof. Follow the chassis through the rotation.
        float ChaseHeight => truck.position.y-(Run?Mathf.Max(0,.94f-truck.transform.up.y):0);

        internal void ResetChase()
        {
            driveLook.Reset();
            heading=truck.rotation.eulerAngles.y;
            height=ChaseHeight;
            inCab=true;
        }

        public void Freeze(bool pause)
        {
            idle = 0;
            Time.timeScale = pause ? 0 : 1;
            // Hide the 3D scene entirely behind the terminal and the baked atlas.
            bool covered = menu.CoversWorld;
            chase.cullingMask = covered ? 0 : worldMask;
            chase.clearFlags = covered ? CameraClearFlags.SolidColor : clearFlags;
            chase.backgroundColor = covered ? TerminalDisplay.Ink : clearColor;
            grade.Covered = covered;
            Options.ApplyGraphics(pause);
            AudioListener.pause = pause;
            if (pause)
            {
                Run?.EndWinch();
                Run?.EndPump();
                Controls.DeactivateInput();
            }
            else if (!foot.Walking) Controls.ActivateInput();
            foot.SetMenu(pause);
        }

        void OnApplicationQuit()
        {
            if(started && Run) { Run.EndPump(); Run.Save(); }
        }

        void OnDestroy()
        {
            menu?.Dispose();
            if(Run && Journal!=null) FieldNotes.Dispose(Journal);
            if (!started) return;
            if (!Application.isEditor)
            {
                Application.targetFrameRate=originalFrameRate;
                QualitySettings.vSyncCount=originalSync;
            }
            AudioListener.pause = false;
            Time.timeScale = 1;
        }

        public void ReturnToTitle()
        {
            if(Run && !Run.Save()) return;
            Reload(4,true);
        }

        public void Begin(Waybill service) => StartCoroutine(EnterBasin(service));

        System.Collections.IEnumerator EnterBasin(Waybill service)
        {
            // Present the loading card before the single-scene handoff.
            yield return null;
            yield return null;
            pending=service ?? new Waybill { seed=Random.Range(1,int.MaxValue) };
            Reload(4,true);
        }

        void Reload(int count,bool title=false)
        {
            restart = title ? default : (State.player, State.climate, menu.Cheats);
            preset = count;
            var scene = gameObject.scene;
#if UNITY_EDITOR
            if (scene.buildIndex < 0)
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(scene.buildIndex);
        }

        void Update()
        {
            Keys.Refresh();
            bool pad = Keys.PadActive;
            bool active = pad || Keys.DesktopActive;
            if (active || Gamepad.current == null) UsingPad = pad;
            if (menu.Tick(Keyboard.current,Gamepad.current)) return;
            if (!Run)
            {
                if (Keys.Pressed(Bind.Empty)) { Reload(0); return; }
                if (Keys.Pressed(Bind.Single)) { Reload(1); return; }
                if (Keys.Pressed(Bind.Stack)) { Reload(4); return; }
                if (Keys.Pressed(Bind.Cycle)) { Reload(preset==0 ? 1 : preset==1 ? 4 : 0); return; }
                if (Keys.Pressed(Bind.Reset) || truck.position.y < -12 || chase.transform.position.y < -12)
                { Reload(preset); return; }
            }
            foot.Tick();
            if(Run) Run.Tick();
            bool driving = !foot.Walking;
            if (inCab != driving) driveLook.Reset();
            if (!inCab || !driving || active ||
                truck.linearVelocity.sqrMagnitude > .0225f || truck.angularVelocity.sqrMagnitude > .015f)
                idle = 0;
            else idle += Time.unscaledDeltaTime;
            inCab = driving;
        }

        // State is the live record. Refresh before an immediate read between
        // physics and LateUpdate, e.g. when pausing a moving vehicle.
        public void RefreshState()
        {
            State.truck.Observe(truck);
            State.truck.engineOn=driver.isStarted;
            State.truck.gear=(int)driver.currentGear;
            foot.Observe(State.player);
        }

        void LateUpdate()
        {
            RefreshState();
            if (menu.CoversWorld || menu.Inspecting || foot.Walking) return;
            int view=Run || menu.Previewing?Options.roadView:2;
            chase.fieldOfView = view switch { 0=>58, 1=>64, _=>52 };
            var body = truck.transform;
            float dt = Time.deltaTime;
            heading = Mathf.LerpAngle(heading,body.eulerAngles.y,1-Mathf.Exp(-9*dt));
            height = Mathf.Lerp(height,ChaseHeight,1-Mathf.Exp(-10*dt));
            driveLook.Follow(chase.transform, body, heading, height, foot.DriveDelta, dt, Run && Run.Pulling);
            // Open the view towards the skyline with a wider lens. Keep
            // the tailgate low in frame, clear of the navigation display.
            if(view!=2) chase.transform.Rotate(view==0?-2.35f:-4.7f,0,0);
        }

        void OnGUI()
        {
            if (Event.current.type == EventType.Repaint && menu != null && (Run || menu.Open || idle>5 || foot.ShowInteraction))
                menu.Draw();
        }
    }
}
