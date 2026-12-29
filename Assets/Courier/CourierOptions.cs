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
        public int version=1, service;
        public float volume=1, lookSensitivity=1;
        public bool postProcessing=true, vsync, noFlashes;
        public int dithering=2, frameLimit=-1, pixelHeight=360, readout, roadView;
        public WindowMode windowMode;
        public int width, height;
        public List<BindingChoice> controls=new();

        public static CourierOptions FromDisplay() => new()
        {
            windowMode=Screen.fullScreenMode switch {
                FullScreenMode.ExclusiveFullScreen => WindowMode.Fullscreen,
                FullScreenMode.FullScreenWindow => WindowMode.Borderless,
                _ => WindowMode.Windowed
            },
            width=Screen.width,height=Screen.height,
            vsync=QualitySettings.vSyncCount>0,
            frameLimit=Application.targetFrameRate
        };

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
            if(Application.isEditor || Application.isBatchMode) return;
            var size=Screen.mainWindowDisplayInfo;
            // Fullscreen uses the chosen resolution. Borderless always follows the desktop.
            bool desktop=windowMode==WindowMode.Borderless;
            var mode=windowMode switch {
                WindowMode.Fullscreen when Application.platform==RuntimePlatform.WindowsPlayer => FullScreenMode.ExclusiveFullScreen,
                WindowMode.Fullscreen or WindowMode.Borderless => FullScreenMode.FullScreenWindow,
                _ => FullScreenMode.Windowed
            };
            Screen.SetResolution(desktop?size.width:width,desktop?size.height:height,mode);
        }
    }

    [Serializable]
    public sealed class BindingChoice
    {
        public string action, desktop, gamepad;
    }
}
