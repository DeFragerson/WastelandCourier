using UnityEngine;
using UnityEngine.InputSystem;

namespace Courier
{
    // UI navigation stays available even if all gameplay keys are rebound.
    public readonly struct MenuInput
    {
        public readonly Keyboard keyboard;
        public readonly Gamepad pad;
        public readonly bool back, cancel, up, down, next, accept, click, held, moved;
        public readonly int horizontal, vertical;
        public readonly float scroll;
        public readonly Vector2 pointer;
        public MenuInput(Keyboard k, Gamepad p, float scale, Vector2 offset, ref Vector2 previous)
        {
            keyboard=k;
            pad=p;
            cancel=(k!=null && k.escapeKey.wasPressedThisFrame) || (p!=null && p.startButton.wasPressedThisFrame);
            back=cancel || (p!=null && p.buttonEast.wasPressedThisFrame);
            up=(k!=null && (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame)) ||
               (p!=null && (p.dpad.up.wasPressedThisFrame || p.leftStick.up.wasPressedThisFrame));
            down=(k!=null && (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame)) ||
                 (p!=null && (p.dpad.down.wasPressedThisFrame || p.leftStick.down.wasPressedThisFrame));
            vertical=down?1:up?-1:0;
            bool left=(k!=null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) ||
                      (p!=null && (p.dpad.left.wasPressedThisFrame || p.leftStick.left.wasPressedThisFrame));
            bool right=(k!=null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) ||
                       (p!=null && (p.dpad.right.wasPressedThisFrame || p.leftStick.right.wasPressedThisFrame));
            horizontal=right?1:left?-1:0;
            next=k!=null && k.tabKey.wasPressedThisFrame;
            accept=(k!=null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) ||
                   (p!=null && p.buttonSouth.wasPressedThisFrame);
            var m=Mouse.current;
            pointer=m==null?new Vector2(-1,-1):m.position.ReadValue();
            if(m!=null) pointer=new Vector2(pointer.x,Screen.height-pointer.y);
            pointer=(pointer-offset)/scale;
            click=m!=null && m.leftButton.wasPressedThisFrame;
            held=m!=null && m.leftButton.isPressed;
            scroll=m==null?0:m.scroll.ReadValue().y;
            moved=click || (pointer-previous).sqrMagnitude>.1f;
            previous=pointer;
        }
    }
}
