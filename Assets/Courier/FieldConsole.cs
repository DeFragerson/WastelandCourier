using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using static Courier.MenuInput;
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
            if(a[0] is "cheats" or "sv_cheats")
            {
                if(a.Length!=2) return "cheats on | off";
                if(a[1] is "on" or "1") Enabled=true;
                else if(a[1] is "off" or "0") Enabled=false;
                else return "cheats on | off";
                return Enabled ? "cheats enabled  /  type help for commands" : "cheats disabled";
            }
            if(!Enabled) return "locked  /  type cheats on to enable commands";
            return a[0] switch {
                "help" => TimeHelp+"\n"+WeatherHelp+"\nstatus   /   cheats off   /   up and down for history",
                "status" => Status(),
                "time" or "weather" when a.Length==1 => Status(),
                "time" => TimeCommand(a),
                "weather" => WeatherCommand(a),
                _ => "unknown command  /  type help"
            };
        }

        static double? Hour(string text)
        {
            if(text is "day" or "noon") return 12;
            if(text is "night" or "midnight") return 0;
            if(text is "dawn" or "sunrise") return 6;
            if(text is "dusk" or "sunset") return 18;
            var parts=text.Split(':');
            if(parts.Length==1 && Number(text,out float n) && n<24) return n;
            if(parts.Length==2 && int.TryParse(parts[0],out int h) && h>=0 && h<24 &&
                int.TryParse(parts[1],out int m) && m>=0 && m<60) return h+m/60d;
            return null;
        }

        string TimeCommand(string[] a)
        {
            if(a.Length==2 && Hour(a[1]) is double hour) State.hour=hour;
            else if(a.Length==3 && a[1]=="speed" && Number(a[2],out float rate) && rate<=120) State.rate=rate;
            else return TimeHelp;
            return Status();
        }

        string WeatherCommand(string[] a)
        {
            if(a.Length>3) return WeatherHelp;
            if(a[1] is "auto" or "next" or "clear")
            {
                if(a.Length!=2) return WeatherHelp;
                if(a[1]=="auto") forecast.Auto();
                else if(a[1]=="next") forecast.Next();
                else forecast.Force("clear",0);
                return Status();
            }
            bool storm=a[1]=="storm";
            float amount=storm?1:.5f;
            if(a.Length==3)
            {
                var text=a[2];
                bool percent=text.EndsWith("%",StringComparison.Ordinal);
                if(!Number(percent?text[..^1]:text,out amount)) return WeatherHelp;
                if(percent) amount/=100;
                if(amount<0 || amount>1) return WeatherHelp;
            }
            if(storm && amount<Weather.StormThreshold) return "storm requires strength 0.75 to 1";
            if(!forecast.Force(storm?"rain":a[1],amount)) return WeatherHelp;
            if(amount==0) forecast.Force("clear",0);
            return Status();
        }
    }

    public sealed class FieldConsole
    {
        internal static readonly Rect Bounds=new(46,34,1188,297);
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
            ResetLine();
        }

        void ResetLine()
        {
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
            bool shift=device.shiftKey.isPressed;
            char? c=key.keyCode switch {
                Key.Space => ' ', Key.NumpadPeriod => '.',
                Key.Semicolon when shift => ':', Key.Digit5 when shift => '%', Key.Minus when shift => '_',
                >=Key.Numpad0 and <=Key.Numpad9 => (char)('0'+(key.keyCode-Key.Numpad0)),
                _ => key.displayName is { Length: 1 } label ? label[0] : null
            };
            if(c.HasValue) keyText.Add(c.Value);
        }

        void Type(char c)
        {
            if(c<' ' || c>='~' || c=='`' || input.Length>=Limit) return;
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
            if(Pressed(k.enterKey) || Pressed(k.numpadEnterKey))
            {
                string line=input.Trim();
                if(line.Length==0) return;
                if(history.Count==24) history.RemoveAt(0);
                history.Add(line);
                Print("> "+line);
                Print(commands.Execute(line));
                ResetLine();
            }
            else if(Pressed(k.upArrowKey) || Pressed(k.downArrowKey))
            {
                if(index==history.Count) draft=input;
                index=Mathf.Clamp(index+(Pressed(k.upArrowKey)?-1:1),0,history.Count);
                input=index==history.Count ? draft : history[index];
                cursor=input.Length;
            }
            else if(Pressed(k.homeKey)) cursor=0;
            else if(Pressed(k.endKey)) cursor=input.Length;
            else
            {
                var button=k.backspaceKey.isPressed ? k.backspaceKey : k.deleteKey.isPressed ? k.deleteKey :
                    k.leftArrowKey.isPressed ? k.leftArrowKey : k.rightArrowKey.isPressed ? k.rightArrowKey : null;
                if(button==null || (!Pressed(button) && Time.unscaledTime<repeat)) return;
                repeat=Time.unscaledTime+(Pressed(button) ? .36f : .045f);
                if(button==k.backspaceKey && cursor>0) input=input.Remove(--cursor,1);
                else if(button==k.deleteKey && cursor<input.Length) input=input.Remove(cursor,1);
                else if(button==k.leftArrowKey && cursor>0) cursor--;
                else if(button==k.rightArrowKey && cursor<input.Length) cursor++;
            }
        }

        public void Draw(TerminalDisplay screen)
        {
            Fill(Bounds,Ink);
            Bar(Bounds.x,Bounds.y,Bounds.width,2,Green);
            screen.Print(70,65,17,"console  /  "+(Enabled?"cheats on":"locked"),Bright);
            screen.Print(734,65,15,"[esc] close",Green,475,TextAnchor.MiddleRight);
            Bar(70,89,1140,2,Rule);
            int y=110;
            foreach(string line in output)
            {
                screen.Print(70,y,17,line,line.StartsWith("> ")?Dim:Green,1138);
                y+=23;
            }
            Bar(70,274,1140,2,Rule);
            screen.Print(70,301,18,"> "+input,Bright,1140);
            if(Time.unscaledTimeAsDouble%1.04<.6)
                Bar(70+(2+cursor)*10.8f,311,10,2,Bright);
        }
    }
}
