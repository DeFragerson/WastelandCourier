using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Courier
{
    // Use the same cells for layout and pointer hit tests, including gaps.
    internal readonly struct MenuStrip
    {
        readonly Rect first;
        readonly Vector2 step;
        public MenuStrip(float x,float y,float w,float h,float dx=0,float dy=0) =>
            (first,step)=(new Rect(x,y,w,h),new Vector2(dx,dy));
        public Rect this[int i] => new(first.position+step*i,first.size);
        public int Hit(Vector2 pointer,int count)
        {
            for(int i=0;i<count;i++)
                if(this[i].Contains(pointer)) return i;
            return -1;
        }
    }

    // UI navigation stays available even if all gameplay keys are rebound.
    public readonly struct MenuInput
    {
        public readonly Keyboard keyboard;
        public readonly Gamepad pad;
        public readonly bool back, cancel, up, down, next, accept, click, held, moved;
        public readonly int horizontal, vertical;
        public readonly float scroll;
        public readonly Vector2 pointer;
        internal int TabStep => next || Pressed(pad?.rightShoulder) ? 1 : Pressed(pad?.leftShoulder) ? -1 : 0;
        internal static int Cycle(int index,int delta,int count) => (index+delta+count)%count;
        internal static bool Pressed(ButtonControl button) => button?.wasPressedThisFrame==true;
        internal static bool Cancel(Keyboard k,Gamepad p) => Pressed(k?.escapeKey) || Pressed(p?.startButton);
        static bool Direction(ButtonControl arrow,ButtonControl key,ButtonControl dpad,ButtonControl stick) =>
            Pressed(arrow) || Pressed(key) || Pressed(dpad) || Pressed(stick);

        public MenuInput(Keyboard k, Gamepad p, float scale, Vector2 offset, ref Vector2 previous,bool ignoreWarp=false)
        {
            keyboard=k;
            pad=p;
            cancel=Cancel(k,p);
            back=cancel || Pressed(p?.buttonEast);
            up=Direction(k?.upArrowKey,k?.wKey,p?.dpad.up,p?.leftStick.up);
            down=Direction(k?.downArrowKey,k?.sKey,p?.dpad.down,p?.leftStick.down);
            vertical=down?1:up?-1:0;
            bool left=Direction(k?.leftArrowKey,k?.aKey,p?.dpad.left,p?.leftStick.left);
            bool right=Direction(k?.rightArrowKey,k?.dKey,p?.dpad.right,p?.leftStick.right);
            horizontal=right?1:left?-1:0;
            next=Pressed(k?.tabKey);
            accept=Pressed(k?.enterKey) || Pressed(k?.spaceKey) || Pressed(k?.numpadEnterKey) || Pressed(p?.buttonSouth);
            var m=Mouse.current;
            pointer=m==null?new Vector2(-1,-1):m.position.ReadValue();
            if(m!=null) pointer=new Vector2(pointer.x,Screen.height-pointer.y);
            pointer=(pointer-offset)/scale;
            click=Pressed(m?.leftButton);
            held=m?.leftButton.isPressed==true;
            scroll=m?.scroll.ReadValue().y??0;
            moved=click || !ignoreWarp && (pointer-previous).sqrMagnitude>.1f;
            previous=pointer;
        }
    }
}
