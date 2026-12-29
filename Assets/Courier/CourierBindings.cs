using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Courier
{
    // Names are stable preference IDs. Keep the on-foot and driver contexts
    // separate so that e.g. W can be used for both throttle and walking.
    public enum Bind
    {
        Vehicle, Map, Journal, Reset, Empty, Single, Stack, Cycle, Dispatch,
        Gas, Brake, Left, Right, Handbrake, Downshift, Upshift, Engine, SignalLeft, SignalRight, Hazards, Lights, Winch,
        Forward, Backward, StrafeLeft, StrafeRight, Grab, Toggle, Rotate, Roll, Farther, Closer, Jump
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CourierBindings
    {
        public sealed class Definition
        {
            public readonly Bind command;
            public readonly int section;
            public readonly string label, desktop, gamepad, carAction;
            public Definition(Bind command,int section,string label,string desktop,string gamepad,string carAction=null)
            {
                (this.command,this.section,this.label)=(command,section,label);
                (this.desktop,this.gamepad,this.carAction)=(desktop,gamepad,carAction);
            }
        }

        public static readonly Definition[] Catalog={
            new(Bind.Vehicle,0,"enter / exit truck","f","rightStickPress"),
            new(Bind.Map,0,"map","m","leftStickPress"),
            new(Bind.Journal,0,"journal","j","rightShoulder"),
            new(Bind.Reset,0,"recovery / restart","r","select"),
            new(Bind.Empty,0,"empty bed","1",null),
            new(Bind.Single,0,"single crate","2",null),
            new(Bind.Stack,0,"stacked load","3",null),
            new(Bind.Cycle,0,"dispatch / cycle load",null,"buttonNorth"),
            new(Bind.Dispatch,0,"dispatch / search","t",null),

            new(Bind.Gas,1,"accelerate","w","rightTrigger","Accelerate"),
            new(Bind.Brake,1,"brake","s","leftTrigger","Brake"),
            new(Bind.Left,1,"steer left","a",null,"Steer"),
            new(Bind.Right,1,"steer right","d",null,"Steer"),
            new(Bind.Handbrake,1,"handbrake","space","buttonSouth","Handbrake"),
            new(Bind.Downshift,1,"gear down","ctrl","buttonWest","DownShift"),
            new(Bind.Upshift,1,"gear up","shift","buttonEast","UpShift"),
            new(Bind.Engine,1,"engine (hold)","leftAlt",null,"StartCar"),
            new(Bind.SignalLeft,1,"left indicator","q","dpad/left","LeftTurnSignal"),
            new(Bind.SignalRight,1,"right indicator","e","dpad/right","RightTurnSignal"),
            new(Bind.Hazards,1,"hazards","h","dpad/down","HazardLights"),
            new(Bind.Lights,1,"lights / high beams","l","dpad/up","LowBeamLight"),
            new(Bind.Winch,1,"winch (hold)","v","leftShoulder"),

            new(Bind.Forward,2,"walk forward","w",null),
            new(Bind.Backward,2,"walk back","s",null),
            new(Bind.StrafeLeft,2,"step left","a",null),
            new(Bind.StrafeRight,2,"step right","d",null),
            new(Bind.Grab,2,"grab (hold)","mouse/leftButton","rightTrigger"),
            new(Bind.Toggle,2,"grab / release","e","buttonWest"),
            new(Bind.Rotate,2,"rotate (hold)","mouse/rightButton","leftTrigger"),
            new(Bind.Roll,2,"roll","q","leftShoulder"),
            new(Bind.Farther,2,"push away","mouse/scroll/up","dpad/up"),
            new(Bind.Closer,2,"pull closer","mouse/scroll/down","dpad/down"),
            new(Bind.Jump,2,"jump","space","buttonSouth")
        };
        static readonly string[] PadPaths={"buttonSouth","buttonNorth","buttonEast","buttonWest","leftTrigger","rightTrigger",
            "leftShoulder","rightShoulder","leftStickPress","rightStickPress","dpad/left","dpad/right","dpad/up","dpad/down","select"};
        static readonly string[] MousePaths={"leftButton","rightButton","middleButton","backButton","forwardButton"};
        readonly BindingChoice[] assignments=new BindingChoice[Catalog.Length];
        readonly AxisControl[] desktop=new AxisControl[Catalog.Length], pad=new AxisControl[Catalog.Length];
        Keyboard keyboard;
        Mouse mouse;
        Gamepad controller;
        readonly PlayerInput car;

        public CourierBindings(PlayerInput car, List<BindingChoice> choices)
        {
            this.car=car;
            foreach(var d in Catalog)
            {
                string id=d.command.ToString();
                var row=choices.Find(c=>c.action==id);
                if(row==null)
                {
                    row=new BindingChoice {action=id};
                    choices.Add(row);
                }
                // JsonUtility can round-trip an absent string as "". Keep disabled
                // slots disabled and supply defaults for any newly introduced slots.
                row.desktop=RestoreSlot(row.desktop,d.desktop);
                row.gamepad=RestoreSlot(row.gamepad,d.gamepad);
                assignments[(int)d.command]=row;
            }
        }

        static string RestoreSlot(string value,string fallback) =>
            fallback==null || string.IsNullOrEmpty(value) ? fallback : value;

        public string Path(Bind action,bool gamepad)
        {
            var row=assignments[(int)action];
            return gamepad ? row.gamepad : row.desktop;
        }

        public string Name(Bind action,bool gamepad) => Path(action,gamepad) switch
        {
            null => "-",
            "buttonSouth"=>"a","buttonWest"=>"x","buttonEast"=>"b","buttonNorth"=>"y",
            "rightStickPress"=>"r3","leftStickPress"=>"l3","rightShoulder"=>"rb","leftShoulder"=>"lb",
            "rightTrigger"=>"rt","leftTrigger"=>"lt","select"=>"select",
            "mouse/leftButton"=>"lmb","mouse/rightButton"=>"rmb","mouse/middleButton"=>"mmb",
            "mouse/backButton"=>"mouse 4","mouse/forwardButton"=>"mouse 5",
            "mouse/scroll/up"=>"wheel up","mouse/scroll/down"=>"wheel down",
            "leftAlt"=>"l alt","rightAlt"=>"r alt","leftArrow"=>"left","rightArrow"=>"right",
            "upArrow"=>"up","downArrow"=>"down","pageUp"=>"pgup","pageDown"=>"pgdn",
            "backspace"=>"bksp","capsLock"=>"caps","printScreen"=>"print","scrollLock"=>"scr lk",
            "dpad/up"=>"d-up","dpad/down"=>"d-down","dpad/left"=>"d-left","dpad/right"=>"d-right",
            var path => path.ToLowerInvariant()
        };

        // Cache controls by current device. Hot-plugging a pad must not invalidate
        // the input, and menu input must remain available with car input disabled.
        public void Refresh(bool force=false)
        {
            if(!force && keyboard==Keyboard.current && mouse==Mouse.current && controller==Gamepad.current) return;
            keyboard=Keyboard.current; mouse=Mouse.current; controller=Gamepad.current;
            for(int i=0;i<assignments.Length;i++)
            {
                var c=assignments[i];
                desktop[i]=c.desktop==null?null:c.desktop.StartsWith("mouse/") ?
                    mouse?.TryGetChildControl<AxisControl>(c.desktop.Substring(6)) :
                    keyboard?.TryGetChildControl<AxisControl>(c.desktop);
                pad[i]=c.gamepad!=null?controller?.TryGetChildControl<AxisControl>(c.gamepad):null;
            }
        }

        // Hints and idle detection also respond to buttons outside the current bindings.
        internal bool DesktopActive => keyboard?.anyKey.isPressed==true || (mouse!=null &&
            (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed ||
             mouse.backButton.isPressed || mouse.forwardButton.isPressed ||
             mouse.delta.ReadValue().sqrMagnitude>.25f || mouse.scroll.ReadValue().sqrMagnitude>0));

        internal bool PadActive => controller is Gamepad p &&
            (p.leftStick.IsActuated(.18f) || p.rightStick.IsActuated(.18f) ||
             p.rightTrigger.IsActuated(.12f) || p.leftTrigger.IsActuated(.12f) ||
             p.buttonSouth.isPressed || p.buttonWest.isPressed || p.buttonEast.isPressed ||
             p.buttonNorth.isPressed || p.dpad.IsActuated() || p.rightStickButton.isPressed ||
             p.leftStickButton.isPressed || p.startButton.isPressed || p.selectButton.isPressed ||
             p.leftShoulder.isPressed || p.rightShoulder.isPressed);

        public bool Pressed(Bind command) =>
            (desktop[(int)command] is ButtonControl key && key.wasPressedThisFrame) ||
            (pad[(int)command] is ButtonControl button && button.wasPressedThisFrame);

        public bool Held(Bind command) =>
            (desktop[(int)command] is ButtonControl key && key.isPressed) ||
            (pad[(int)command] is ButtonControl button && button.isPressed);

        public float ReachStep(Bind command,float dt) => Path(command,false).StartsWith("mouse/scroll/") ?
            Mathf.Clamp(desktop[(int)command]?.ReadValue()??0,0,3)*.26f +
                ((pad[(int)command]?.ReadValue()??0)*dt*2.5f) :
            Held(command) ? dt*2.5f : 0;

        static bool AllowsWheel(Bind command) => command is Bind.Farther or Bind.Closer;

        static string CaptureButton(InputDevice device,string[] paths)
        {
            if(device!=null)
                foreach(string path in paths)
                    if(device.TryGetChildControl<ButtonControl>(path)?.wasPressedThisFrame==true) return path;
            return null;
        }

        public string Capture(Bind command,bool gamepad)
        {
            if(gamepad) return CaptureButton(controller,PadPaths);
            if(keyboard!=null)
                foreach(var key in keyboard.allKeys)
                {
                    if(!key.wasPressedThisFrame) continue;
                    if(key.keyCode is Key.Escape or Key.Tab or Key.Backquote or Key.LeftMeta or Key.RightMeta) continue;
                    if(key.keyCode is Key.LeftCtrl or Key.RightCtrl) return "ctrl";
                    if(key.keyCode is Key.LeftShift or Key.RightShift) return "shift";
                    return key.name;
                }
            var button=CaptureButton(mouse,MousePaths);
            if(button!=null) return "mouse/"+button;
            if(mouse==null || !AllowsWheel(command)) return null;
            float scroll=mouse.scroll.ReadValue().y;
            return scroll==0 ? null : scroll>0 ? "mouse/scroll/up" : "mouse/scroll/down";
        }

        public bool Change(Bind action,bool gamepad,string path,out string message)
        {
            var current=Catalog[(int)action];
            var old=Path(action,gamepad);
            message="";
            if (old==null || string.IsNullOrEmpty(path)) return false;
            if (path==old) return true;
            foreach(var other in Catalog)
            {
                if (Path(other.command,gamepad)!=path) continue;
                bool sameSection=current.section==other.section;
                if (!sameSection && current.section!=0 && other.section!=0) continue;
                if (!sameSection || (old.StartsWith("mouse/scroll/") && !AllowsWheel(other.command)))
                {
                    message="in use by "+other.label+"  /  choose another";
                    return false;
                }
                Set(other.command,gamepad,old);
                message="swapped with "+other.label;
                break;
            }
            Set(action,gamepad,path);
            Apply();
            return true;
        }
        void Set(Bind action,bool gamepad,string path)
        {
            if(gamepad) assignments[(int)action].gamepad=path;
            else assignments[(int)action].desktop=path;
        }

        public void Defaults()
        {
            foreach(var d in Catalog)
            {
                Set(d.command,false,d.desktop);
                Set(d.command,true,d.gamepad);
            }
            Apply();
        }

        internal void Apply()
        {
            Refresh(true);
            ApplyVehicle();
        }

        static string ControlPath(string path,bool gamepad) =>
            gamepad?"<Gamepad>/"+path:path.StartsWith("mouse/")?"<Mouse>/"+path.Substring(6):"<Keyboard>/"+path;

        void Override(string name,string original,string next)
        {
            var action=car.actions.FindAction("Car/"+name);
            if(action==null) return;
            for(int i=0;i<action.bindings.Count;i++)
                if(action.bindings[i].path==original && action.bindings[i].effectivePath!=next)
                    action.ApplyBindingOverride(i,next);
        }

        void Arrow(string action,string key)
        {
            bool claimed=false;
            foreach(var d in Catalog)
                if(d.section!=2 && Path(d.command,false)==key) claimed=true;
            var path=ControlPath(key,false);
            Override(action,path,claimed?"":path);
        }

        void Remap(Definition d,bool gamepad)
        {
            string before=gamepad?d.gamepad:d.desktop;
            if(before==null) return;
            string original=ControlPath(before,gamepad);
            string next=ControlPath(Path(d.command,gamepad),gamepad);
            Override(d.carAction,original,next);
            if(d.command==Bind.Lights) Override("HighBeamLight",original,next);
        }

        public void ApplyVehicle()
        {
            if(!car) return;
            // Match original binding paths even after a previous remap. Leave the
            // analog steer axis and the controller's tap/hold interactions intact.
            Override("StartCar","<Gamepad>/start","");
            foreach(var d in Catalog)
            {
                if(d.carAction==null) continue;
                Remap(d,false);
                Remap(d,true);
            }
            Arrow("Steer","leftArrow"); Arrow("Steer","rightArrow");
            Arrow("Accelerate","upArrow"); Arrow("Brake","downArrow");
        }
    }
}
