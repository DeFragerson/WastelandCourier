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
        static int preset;
        static bool skipTitle, priorCheats;
        public static CourierOptions Options { get; private set; }
        public static float Sensitivity => Options.lookSensitivity;
        public CourierBindings Keys { get; private set; }
        static PlayerState priorPlayer;
        static ClimateState priorClimate;
        public WeatherSystem Weather { get; private set; }
        public static bool UsingPad { get; private set; }
        int originalFrameRate, originalSync, worldMask;
        CameraClearFlags clearFlags;
        Color clearColor;
        CourierGrade grade;
        Rigidbody truck;
        PlayerInput controls;
        float heading, height, idle;
        readonly DriveLook driveLook = new();
        FootMode foot;
        CourierMenu menu;
        bool inCab;
        bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDefaults()
        {
            preset = 4;
            skipTitle = priorCheats = false;
            Options=null;
            priorPlayer=null;
            priorClimate=null;
            UsingPad = false;
        }

        void Awake()
        {
            Options ??= CourierOptions.FromDisplay();
            State=new WorldState(preset);
            Journal=JournalEntry.LoadAll();
            if (priorPlayer!=null)
            {
                State.player.journalUnlocks.AddRange(priorPlayer.journalUnlocks);
                State.player.journalSelection=priorPlayer.journalSelection;
                priorPlayer=null;
            }
            else
            {
                foreach(var entry in Journal)
                    if(entry.unlockedAtStart) State.player.UnlockEntry(entry.id);
            }
            truck = driver.vehicleRB;
            controls = driver.GetComponent<PlayerInput>();
            Keys=new CourierBindings(controls,Options.controls);
            worldMask=chase.cullingMask;
            clearFlags=chase.clearFlags;
            clearColor=chase.backgroundColor;
            if(priorClimate!=null) State.climate=priorClimate;
            priorClimate=null;
            Weather=gameObject.AddComponent<WeatherSystem>();
            Weather.Setup(State.climate,truck,Resources.Load<SkyProfile>("Valley"));
            grade=gameObject.AddComponent<CourierGrade>();
            foot = gameObject.AddComponent<FootMode>();
            foot.Setup(this);
            gameObject.AddComponent<SurfaceFinish>();
            BedResistance.Bind(truck,foot.Hands);
            for (int i=0; i<crates.Length; i++) crates[i].gameObject.SetActive(i<preset);
            heading = truck.rotation.eulerAngles.y;
            height = truck.position.y;
            menu = new CourierMenu(this,foot,skipTitle,priorCheats);
            priorCheats=false;
            skipTitle = false;
        }

        void Start()
        {
            started = true;
            originalFrameRate=Application.targetFrameRate;
            originalSync=QualitySettings.vSyncCount;
            AudioListener.volume=Options.volume;
            controls.DeactivateInput();
            Keys.Refresh(true);
            Keys.ApplyVehicle();
            Freeze(menu.Open);
            LateUpdate();
        }

        public void Freeze(bool pause)
        {
            idle = 0;
            Time.timeScale = pause ? 0 : 1;
            // Hide the 3D scene entirely behind the terminal and the baked atlas.
            chase.cullingMask=menu.CoversWorld ? 0 : worldMask;
            chase.clearFlags=menu.CoversWorld ? CameraClearFlags.SolidColor : clearFlags;
            chase.backgroundColor=menu.CoversWorld ? TerminalDisplay.Ink : clearColor;
            grade.Covered=menu.CoversWorld;
            Options.ApplyGraphics(pause);
            AudioListener.pause = pause;
            if (pause) controls.DeactivateInput();
            else if (!foot.Walking) controls.ActivateInput();
            foot.SetMenu(pause);
        }

        void OnDestroy()
        {
            menu?.Dispose();
            if (!started) return;
            if (!Application.isEditor)
            {
                Application.targetFrameRate=originalFrameRate;
                QualitySettings.vSyncCount=originalSync;
            }
            AudioListener.pause = false;
            Time.timeScale = 1;
        }

        public void ReturnToTitle() => Reload(4,true);

        void Reload(int count,bool title=false)
        {
            priorPlayer=title ? null : State.player;
            priorClimate=title ? null : State.climate;
            priorCheats=!title && menu.Cheats;
            preset = count;
            skipTitle = !title;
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
            var k = Keyboard.current;
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            bool desktopInput = (k != null && k.anyKey.isPressed) ||
                (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed ||
                 mouse.middleButton.isPressed || mouse.backButton.isPressed || mouse.forwardButton.isPressed || mouse.delta.ReadValue().sqrMagnitude > .25f ||
                 mouse.scroll.ReadValue().sqrMagnitude > 0));
            bool padInput = pad != null && (pad.leftStick.IsActuated(.18f) || pad.rightStick.IsActuated(.18f) ||
                pad.rightTrigger.IsActuated(.12f) || pad.leftTrigger.IsActuated(.12f) ||
                pad.buttonSouth.isPressed || pad.buttonWest.isPressed || pad.buttonEast.isPressed ||
                pad.buttonNorth.isPressed || pad.dpad.IsActuated() || pad.rightStickButton.isPressed ||
                pad.leftStickButton.isPressed || pad.startButton.isPressed || pad.selectButton.isPressed ||
                pad.leftShoulder.isPressed || pad.rightShoulder.isPressed);
            if (padInput || desktopInput || pad == null) UsingPad = padInput;
            if (menu.Tick(k,pad)) return;
            if (Keys.Pressed(Bind.Empty)) Reload(0);
            else if (Keys.Pressed(Bind.Single)) Reload(1);
            else if (Keys.Pressed(Bind.Stack)) Reload(4);
            else if (Keys.Pressed(Bind.Cycle)) Reload(preset==0 ? 1 : preset==1 ? 4 : 0);
            else if (Keys.Pressed(Bind.Reset) || truck.position.y < -12 || chase.transform.position.y < -12) Reload(preset);
            else
            {
                foot.Tick();
                bool driving = !foot.Walking;
                if (inCab != driving) driveLook.Reset();
                if (!inCab || !driving || desktopInput || padInput ||
                    truck.linearVelocity.sqrMagnitude > .0225f || truck.angularVelocity.sqrMagnitude > .015f)
                    idle = 0;
                else idle += Time.unscaledDeltaTime;
                inCab = driving;
            }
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
            if (menu.CoversWorld || foot.Walking) return;
            chase.fieldOfView = 52;
            var body = truck.transform;
            float dt = Time.deltaTime;
            heading = Mathf.LerpAngle(heading,body.eulerAngles.y,1-Mathf.Exp(-9*dt));
            height = Mathf.Lerp(height,body.position.y,1-Mathf.Exp(-10*dt));
            driveLook.Follow(chase.transform, body, heading, height, foot.DriveDelta, dt);
        }

        void OnGUI()
        {
            if (Event.current.type == EventType.Repaint && menu != null && (menu.Open || idle>5 || foot.ShowInteraction))
                menu.Draw();
        }
    }
}
