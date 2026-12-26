using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using static Courier.TerminalDisplay;

namespace Courier
{
    // Small allowlist of local commands. No arbitrary code execution, file IO,
    // or console permissions in save data.
    public sealed class ConsoleCommands
    {
        public bool Enabled { get; private set; }
        readonly Forecast forecast;
        ClimateState State => forecast.state;

        public ConsoleCommands(Forecast forecast,bool enabled=false)
        {
            this.forecast=forecast;
            Enabled=enabled;
        }

        static bool Number(string text,out float n) =>
            float.TryParse(text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n) && float.IsFinite(n);

        const string TimeHelp="time day | night | dawn | dusk | hh:mm   /   time speed 0..120";
        const string WeatherHelp="weather clear | auto | next | storm   /   weather rain | fog [0..1]";
        public string Status()
        {
            var s=State;
            var mode=s.automatic ? $"auto {Mathf.CeilToInt(s.remaining)}s" : "manual";
            string amount=s.strength>0 ? $" {s.strength:P0}".Replace(" %","%") : "";
            return $"day {s.day:00}  {s.Clock}  {s.rate:0.##}x    {s.Description}{amount}    {mode}    grip {s.Current.Grip*100:0}%";
        }

        public string Execute(string line)
        {
            var a=line.Trim().ToLowerInvariant().Split(' ',StringSplitOptions.RemoveEmptyEntries);
            if(a.Length==0) return "";
            if(a[0]=="cheats" || a[0]=="sv_cheats")
            {
                if(a.Length!=2) return "cheats on | off";
                if(a[1] is "on" or "1") Enabled=true;
                else if(a[1] is "off" or "0") Enabled=false;
                else return "cheats on | off";
                return Enabled ? "cheats enabled  /  type help for commands" : "cheats disabled";
            }
            if(!Enabled) return "locked  /  type cheats on to enable commands";
            switch(a[0])
            {
                case "help": return TimeHelp+"\n"+WeatherHelp+"\nstatus   /   cheats off   /   up and down for history";
                case "status": return Status();
                case "time": return TimeCommand(a);
                case "weather": return WeatherCommand(a);
                default: return "unknown command  /  type help";
            }
        }

        string TimeCommand(string[] a)
        {
            if(a.Length==1) return Status();
            if(a.Length==3 && a[1]=="speed" && Number(a[2],out float rate) && rate<=120)
            {
                State.rate=rate;
                return Status();
            }
            if(a.Length!=2) return TimeHelp;
            double hour;
            switch(a[1])
            {
                case "day": case "noon": hour=12; break;
                case "night": case "midnight": hour=0; break;
                case "dawn": case "sunrise": hour=6; break;
                case "dusk": case "sunset": hour=18; break;
                default:
                    var parts=a[1].Split(':');
                    if(parts.Length==1 && Number(a[1],out float n) && n<24) hour=n;
                    else if(parts.Length==2 && int.TryParse(parts[0],out int h) && h>=0 && h<24 &&
                        int.TryParse(parts[1],out int m) && m>=0 && m<60) hour=h+m/60d;
                    else return TimeHelp;
                    break;
            }
            State.hour=hour;
            return Status();
        }

        string WeatherCommand(string[] a)
        {
            if(a.Length==1) return Status();
            if(a.Length>3) return WeatherHelp;
            if(a[1] is "auto" or "next" or "clear")
            {
                if(a.Length!=2) return WeatherHelp;
                if(a[1]=="auto") forecast.Auto();
                else if(a[1]=="next") forecast.Next();
                else forecast.Force("clear",0);
            }
            else
            {
                float amount=a[1]=="storm"?1:.5f;
                if(a.Length==3)
                {
                    var text=a[2];
                    bool percent=text.EndsWith("%",StringComparison.Ordinal);
                    if(!Number(percent?text[..^1]:text,out amount)) return WeatherHelp;
                    if(percent) amount/=100;
                    if(amount<0 || amount>1) return WeatherHelp;
                }
                string id=a[1]=="storm" ? "rain" : a[1];
                if(a[1]=="storm" && amount<Weather.StormThreshold) return "storm requires strength 0.75 to 1";
                if(!forecast.Force(id,amount)) return WeatherHelp;
                if(amount==0) forecast.Force("clear",0);
            }
            return Status();
        }
    }

    public sealed class FieldConsole
    {
        readonly ConsoleCommands commands;
        const int Limit=80, Rows=7;
        readonly List<string> history=new();
        readonly Queue<string> output=new();
        readonly List<char> keyText=new();
        bool receivedText;
        Keyboard device;
        int cursor, index;
        string input="", draft="";
        float repeat;
        public bool Enabled => commands.Enabled;

        public FieldConsole(Forecast forecast,bool enabled)
        {
            commands=new ConsoleCommands(forecast,enabled);
            Print(enabled ? "type help for commands" : "type cheats on to enable commands");
        }

        void Print(string s)
        {
            foreach(var line in s.Split('\n'))
            {
                while(output.Count>=Rows) output.Dequeue();
                output.Enqueue(line);
            }
        }

        public void Open(Keyboard k)
        {
            Close();
            device=k;
            if(device!=null)
            {
                device.onTextInput+=Type;
                InputSystem.onEvent+=ReadKey;
            }
            index=history.Count;
            input=draft="";
            cursor=0;
        }
        public void Close()
        {
            if(device!=null)
            {
                device.onTextInput-=Type;
                InputSystem.onEvent-=ReadKey;
            }
            keyText.Clear();
            receivedText=false;
            device=null;
        }

        // Some Linux players deliver key events but no printable text. Keep
        // their event order, and prefer layout-aware text if available.
        void ReadKey(InputEventPtr evt,InputDevice source)
        {
            if(source!=device || keyText.Count>=Limit || device.ctrlKey.isPressed || device.altKey.isPressed ||
               evt.GetFirstButtonPressOrNull() is not KeyControl key) return;
            var code=key.keyCode;
            bool shift=device.shiftKey.isPressed;
            if(code==Key.Space) keyText.Add(' ');
            else if(code==Key.Semicolon && shift) keyText.Add(':');
            else if(code==Key.Digit5 && shift) keyText.Add('%');
            else if(code==Key.Minus && shift) keyText.Add('_');
            else if(code==Key.NumpadPeriod) keyText.Add('.');
            else if(code>=Key.Numpad0 && code<=Key.Numpad9)
                keyText.Add((char)('0'+(code-Key.Numpad0)));
            else if(key.displayName is { Length: 1 } label) keyText.Add(label[0]);
        }

        void Type(char c)
        {
            if(c<' ' || c>'~' || c=='`' || c=='~' || input.Length>=Limit) return;
            receivedText=true;
            input=input.Insert(cursor++,char.ToLowerInvariant(c).ToString());
        }
        public void Tick(Keyboard k)
        {
            if(k==null) return;
            if(k!=device) Open(k);
            if(!receivedText)
                foreach(char c in keyText) Type(c);
            receivedText=false;
            keyText.Clear();
            if(k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
            {
                string line=input.Trim();
                if(line.Length==0) return;
                if(history.Count==24) history.RemoveAt(0);
                history.Add(line);
                Print("> "+line);
                Print(commands.Execute(line));
                index=history.Count;
                input=draft="";
                cursor=0;
            }
            else if(k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)
            {
                if(index==history.Count) draft=input;
                index=Mathf.Clamp(index+(k.upArrowKey.wasPressedThisFrame?-1:1),0,history.Count);
                input=index==history.Count ? draft : history[index];
                cursor=input.Length;
            }
            else if(k.homeKey.wasPressedThisFrame) cursor=0;
            else if(k.endKey.wasPressedThisFrame) cursor=input.Length;
            else
            {
                var button=k.backspaceKey.isPressed ? k.backspaceKey : k.deleteKey.isPressed ? k.deleteKey :
                    k.leftArrowKey.isPressed ? k.leftArrowKey : k.rightArrowKey.isPressed ? k.rightArrowKey : null;
                if(button==null || (!button.wasPressedThisFrame && Time.unscaledTime<repeat)) return;
                repeat=Time.unscaledTime+(button.wasPressedThisFrame?.36f:.045f);
                if(button==k.backspaceKey && cursor>0) input=input.Remove(--cursor,1);
                else if(button==k.deleteKey && cursor<input.Length) input=input.Remove(cursor,1);
                else if(button==k.leftArrowKey && cursor>0) cursor--;
                else if(button==k.rightArrowKey && cursor<input.Length) cursor++;
            }
        }

        public void Draw(TerminalDisplay screen)
        {
            Fill(new Rect(46,34,1188,297),Ink);
            Fill(new Rect(46,34,1188,2),Green);
            screen.Print(70,65,17,"console  /  "+(Enabled?"cheats on":"locked"),Bright);
            screen.Print(734,65,15,"[esc] close",Green,475,TextAnchor.MiddleRight);
            Fill(new Rect(70,89,1140,2),Rule);
            int y=110;
            foreach(string line in output)
            {
                screen.Print(70,y,17,line,line.StartsWith("> ")?Dim:Green,1138);
                y+=23;
            }
            Fill(new Rect(70,274,1140,2),Rule);
            screen.Print(70,301,18,"> "+input,Bright,1140);
            if(Time.unscaledTimeAsDouble%1.04<.6)
                Fill(new Rect(70+(2+cursor)*10.8f,311,10,2),Bright);
        }
    }
}
