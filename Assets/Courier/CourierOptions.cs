using System;
using System.Collections.Generic;
using UnityEngine;

namespace Courier
{
    public enum WindowMode { Windowed, Fullscreen, Borderless }

    // Preferences live independently of a particular world or its progress.
    [Serializable]
    public sealed class CourierOptions
    {
        public int version=1;
        public float volume=1, lookSensitivity=1;
        public bool postProcessing=true, vsync;
        public int dithering=2, frameLimit=-1, pixelHeight=360;
        public WindowMode windowMode;
        public int width, height;
        public List<BindingChoice> controls=new();

        public static CourierOptions FromDisplay()
        {
            var mode=Screen.fullScreenMode;
            return new CourierOptions {
                windowMode=mode==FullScreenMode.ExclusiveFullScreen ? WindowMode.Fullscreen :
                    mode==FullScreenMode.FullScreenWindow ? WindowMode.Borderless : WindowMode.Windowed,
                width=Screen.width,height=Screen.height,
                vsync=QualitySettings.vSyncCount>0,
                frameLimit=Application.targetFrameRate
            };
        }

        public void ApplyGraphics(bool menu)
        {
            if (RenderSettings.sun)
                RenderSettings.sun.shadows=LightShadows.Soft;
            if (Application.isEditor) return;
            QualitySettings.vSyncCount=!menu && vsync ? 1 : 0;
            Application.targetFrameRate=menu && (frameLimit<=0 || frameLimit>60) ? 60 : frameLimit;
        }

        public void SetDisplay()
        {
            if(Application.isEditor) return;
            var size=Screen.mainWindowDisplayInfo;
            // Fullscreen uses the chosen resolution. Borderless always follows the desktop.
            if(windowMode==WindowMode.Borderless)
                Screen.SetResolution(size.width,size.height,FullScreenMode.FullScreenWindow);
            else
            {
                var mode=FullScreenMode.Windowed;
                if(windowMode==WindowMode.Fullscreen)
                    mode=Application.platform==RuntimePlatform.WindowsPlayer ?
                        FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;
                Screen.SetResolution(width,height,mode);
            }
        }
    }

    [Serializable]
    public sealed class BindingChoice
    {
        public string action, desktop, gamepad;
    }
}
