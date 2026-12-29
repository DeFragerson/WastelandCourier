using System;

namespace Courier
{
    // Short, non-musical PCM effects. All timing is in seconds or Hz. Generate
    // once on vehicle assembly, never inside the physics or audio callbacks.
    static class RigSoundBank
    {
        public const int Rate=24000;

        internal static UnityEngine.AudioClip Clip(string name,float[] data)
        {
            var clip=UnityEngine.AudioClip.Create(name,data.Length,1,Rate,false);
            clip.hideFlags=UnityEngine.HideFlags.DontSave;
            clip.SetData(data,0);
            return clip;
        }
        const float Tau=2*(float)Math.PI;

        struct Noise
        {
            uint seed;
            public Noise(uint seed) => this.seed=seed;
            public float Next()
            {
                seed=unchecked(seed*1664525u+1013904223u);
                return (seed>>8)*(1f/8388608)-1;
            }
        }

        // A damped two-pole filter makes impulses ring at a body resonance.
        struct Chamber
        {
            readonly float a,b,gain;
            float prev,last;
            public Chamber(float hz,float decay)
            {
                float pole=MathF.Exp(-decay/Rate), angle=Tau*hz/Rate;
                a=2*pole*MathF.Cos(angle);
                b=-pole*pole;
                gain=MathF.Sin(angle);
                prev=last=0;
            }
            public float Tick(float pulse)
            {
                float value=pulse*gain+a*last+b*prev;
                prev=last;
                return last=value;
            }
        }

        static float[] Finish(float[] wave,float rms,int overlap=0)
        {
            if(overlap>0)
            {
                // Remove DC from the one-sided combustion impulses. The tail
                // overlap also masks the short startup of this high-pass filter.
                float low=0;
                for(int i=0;i<wave.Length;i++)
                {
                    low+=(wave[i]-low)*.0072f;
                    wave[i]-=low;
                }
                int end=wave.Length-overlap;
                for(int i=0;i<overlap;i++)
                {
                    float t=i/(float)overlap;
                    wave[i]=wave[end+i]*(1-t)+wave[i]*t;
                }
                Array.Resize(ref wave,end);
            }
            double power=0;
            foreach(float x in wave) power+=x*x;
            float gain=rms/(float)Math.Sqrt(Math.Max(1e-14,power/wave.Length));
            for(int i=0;i<wave.Length;i++)
            {
                float x=wave[i]*gain;
                wave[i]=x/MathF.Sqrt(1+x*x);
            }
            return wave;
        }

        // Six uneven compressions per two turns at 900 rpm. Use two recordings
        // of the same cycle to crossfade from quiet valves to a loaded exhaust.
        public static float[] Diesel(bool loaded)
        {
            const int cycles=18, overlap=Rate/10;
            var samples=new float[cycles*3200+overlap];
            var random=new Noise(loaded ? 351u : 97u);
            var block=new Chamber(87,79);
            var stack=new Chamber(154,108);
            var intake=new Chamber(312,149);
            var valve=new Chamber(1140,475);
            float[] cylinders={1.04f,.86f,1,.91f,1.08f,.94f};
            float pressure=0, tick=0;
            int index=0, next=0;
            for(int i=0;i<samples.Length;i++)
            {
                float hiss=random.Next();
                if(i>=next)
                {
                    pressure=cylinders[index%6]*(1+hiss*.11f);
                    next=(++index*3200)/6+(int)(random.Next()*6);
                }
                if(next-i==104) tick=.92f+random.Next()*.26f;
                float bang=pressure*pressure;
                var low=block.Tick(bang*.13f)+stack.Tick(bang*.11f);
                var rattle=intake.Tick((.086f+.103f*hiss)*bang);
                var high=valve.Tick((.089f+.209f*hiss)*tick+(.004f+.038f*bang)*hiss);
                samples[i]=loaded ? low+2.42f*rattle+1.72f*high : low+.91f*rattle+2.32f*high;
                pressure*=.977f;
                tick*=.948f;
            }
            return Finish(samples,.24f,overlap);
        }

        // Restrained broadband beds, with grit strikes and a scrub tone
        // mixed into the appropriate surfaces. Vary their pitch with travel.
        public static float[] Wash(string kind)
        {
            bool wind=kind=="wind", grit=kind=="gravel", scrub=kind=="slide", water=kind=="water";
            const int overlap=Rate/7;
            var samples=new float[(wind?5:2)*Rate+overlap];
            var random=new Noise(wind?117u:grit?1105u:scrub?362u:water?147u:1020u);
            var roar=new Chamber(wind?164:107,wind?240:176);
            var body=new Chamber(wind?473:289,wind?325:440);
            var sand=new Chamber(scrub?852:1760,scrub?127:1460);
            float gravel=0, gust=0;
            for(int i=0;i<samples.Length;i++)
            {
                float noise=random.Next();
                if(grit && noise>.991f) gravel=.24f+random.Next()*.25f;
                gravel*=.983f;
                gust+=(noise-gust)*.00035f;
                float low=roar.Tick(noise*.1f), mid=body.Tick(noise*.12f);
                float high=sand.Tick((gravel+(wind?.026f:scrub?.26f:.105f))*noise);
                samples[i]=wind ? (low+.53f*mid+high)*(1+gust*16) :
                    water ? (.14f*low+.52f*mid+1.82f*high+.09f*noise)*(1+gust*23) :
                    low*.65f+mid+high+gravel*(noise*1.35f+mid*1.8f);
            }
            return Finish(samples,.175f,overlap);
        }

        // Cable catches, threaded drum and a small worm gear. Keep the gear
        // whine above the engine so a load on the winch is easy to hear.
        public static float[] Reel()
        {
            const int overlap=Rate/8;
            var samples=new float[2*Rate+overlap];
            var random=new Noise(922u);
            var drum=new Chamber(172,135);
            var gear=new Chamber(693,163);
            var cable=new Chamber(1720,796);
            float pulse=0, phase=0, rub=0;
            for(int i=0;i<samples.Length;i++)
            {
                float noise=random.Next();
                if(i%(Rate/10)==0) pulse=.9f+.1f*noise;
                rub+=(noise-rub)*.0017f;
                phase+=Tau*(341+14*MathF.Sin(3.5f*Tau*i/Rate)+168*rub)/Rate;
                pulse*=.981f;
                samples[i]=drum.Tick(.21f*pulse+noise*.063f)+gear.Tick(.039f*noise+.007f*MathF.Sin(2*phase))
                    +.15f*MathF.Sin(phase)+cable.Tick(noise*(.061f+.37f*pulse))+pulse*noise;
            }
            return Finish(samples,.19f,overlap);
        }

        static float[] Footfall()
        {
            var samples=new float[Rate/3];
            var random=new Noise(109u);
            var heel=new Chamber(121,51);
            var toe=new Chamber(308,170);
            var grit=new Chamber(1458,1110);
            float sand=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)Rate, noise=random.Next();
                float force=MathF.Min(1,t*113)*MathF.Exp(-26*t);
                float drag=MathF.Max(t-.05f,0);
                float scuff=MathF.Min(1,drag*36)*MathF.Exp(-19*drag);
                if(noise>.991f) sand=.35f+random.Next()*.33f;
                sand*=.979f;
                samples[i]=heel.Tick(.047f*noise*force)+toe.Tick(.029f*noise*(scuff+force))
                    +grit.Tick((.074f+sand)*(scuff+.5f*force)*noise)+.063f*noise*scuff;
            }
            return Finish(samples,.112f);
        }

        // One brief event per settlement. A strike excites three unequal
        // modes of the same body. Air and friction use a broader resonance,
        // with optional stick-slip chatter as the moving part takes strain.
        public static float[] Work(int site)
        {
            var samples=new float[Rate*8/5];
            var noise=new Noise((uint)(811+site*177));
            void Hit(float at,float gain,float hz,float decay)
            {
                var body=new Chamber(hz,decay);
                var edge=new Chamber(hz*2.63f,decay*1.87f);
                var bite=new Chamber(hz*4.17f,decay*5);
                int start=(int)(at*Rate), end=Math.Min(samples.Length,start+(int)(Rate*7/decay));
                float contact=1;
                for(int i=start;i<end;i++)
                {
                    float drive=i==start?1:0;
                    if(i-start<128)
                    {
                        drive+=contact*noise.Next()*.19f;
                        contact*=.945f;
                    }
                    samples[i]+=gain*(body.Tick(drive)+.54f*edge.Tick(drive)+.37f*bite.Tick(drive));
                }
            }
            void Rub(float at,float seconds,float gain,float hz,float decay,float chatter=0)
            {
                var band=new Chamber(hz,decay);
                int start=(int)(at*Rate), count=(int)(seconds*Rate);
                gain*=MathF.Sqrt(12*decay/Rate);
                float phase=0, grain=0;
                for(int i=0;i<count;i++)
                {
                    float t=i/(float)count, n=noise.Next();
                    grain+=(n-grain)*.005f;
                    phase+=chatter*(.74f+.53f*t+grain*2)/Rate;
                    if(phase>=1) phase--;
                    float force=n*(.18f+.82f*MathF.Max(0,1-phase*3));
                    float env=MathF.Min(1,t*19)*MathF.Min(1,(1-t)*4);
                    samples[start+i]+=band.Tick(force)*env*gain;
                }
            }
            switch(site)
            {
                case 0: // Switchyard. Buffers meet, then a little slack runs out.
                    Hit(.02f,1,87,11); Hit(.085f,.63f,304,14); Hit(.33f,.49f,137,12);
                    Rub(.11f,.84f,.19f,630,930,16); break;
                case 1: // Cinder. Pressure relief and spring return.
                    Hit(.02f,1,562,39); Rub(.044f,1.13f,.32f,1930,4200);
                    Rub(.08f,.7f,.23f,597,630); Hit(1.17f,.65f,364,27); break;
                case 2: // Longwave. The relay opens on a burst of static.
                    Hit(.02f,.76f,929,86); Hit(.068f,.48f,1630,94);
                    Rub(.08f,.24f,.36f,1420,1670,49); Rub(.37f,.56f,.31f,2100,2900,91);
                    Hit(.94f,.64f,788,76); break;
                case 3: // Kiln Nine. Hammer, bounce, second blow.
                    Hit(.02f,.94f,781,6); Hit(.11f,.49f,1586,16);
                    Hit(.69f,1,769,6); Hit(.71f,.85f,219,22); break;
                case 4: // Iron Market. Tray on wood, enamel cups settling.
                    Hit(.04f,1,182,18); Hit(.15f,.43f,1522,17);
                    Hit(.31f,.38f,1201,14); Hit(.39f,.2f,1579,21); break;
                case 5: // The Siphon. Uneven strokes in a water hammer.
                    Rub(.05f,1.27f,.33f,217,290,9);
                    Hit(.04f,1,114,20); Hit(.54f,.71f,133,25); Hit(1.14f,.88f,116,19); break;
                case 6: // Mercy Hill. A gust catches the canvas.
                    Rub(.02f,1.44f,.25f,415,1020,6); Rub(.38f,.68f,.14f,1743,3480,17);
                    Hit(.54f,.78f,113,44); Hit(.85f,.5f,127,47); break;
                case 7: // Floodgate. Chain runs through the hoist, water surges.
                    for(int i=0;i<6;i++) Hit(.02f+i*(.104f-.005f*i),.68f,485+54*noise.Next(),34);
                    Hit(.52f,1,94,11); Rub(.44f,1.12f,.27f,337,615); break;
                case 8: // Northstar. Slew the dish through its reduction gear.
                    Hit(.03f,.6f,313,32); Rub(.05f,1.28f,.47f,184,50,46);
                    Rub(.16f,1.08f,.25f,713,97,46); Hit(1.35f,.52f,311,33); break;
                case 9: // Reed Port. A stay tightens and the hull shifts on its blocks.
                    Rub(.01f,.84f,.49f,722,265,82); Rub(.29f,.87f,.81f,284,68,36);
                    Hit(.94f,.48f,966,10); Hit(1.1f,.85f,124,15); break;
            }
            for(int i=0;i<Rate/64;i++) samples[^(i+1)]*=i/(float)(Rate/64);
            return Finish(samples,.088f);
        }

        // A single call from each night sighting, including a damped return
        // from the far bank. Steam pressure and cable strain both wander.
        public static float[] Echo(int id)
        {
            static float Swell(float t,float start,float rise,float end,float fall) =>
                MathF.Max(0,MathF.Min(1,MathF.Min((t-start)/rise,(end-t)/fall)));

            bool rail=id==0, boat=id==1;
            var wave=new float[Rate*9/2];
            var noise=new Noise((uint)(6211+403*id));
            var frame=new Chamber(rail?122:boat?211:384,rail?42:boat?190:72);
            var edge=new Chamber(rail?493:boat?578:891,rail?73:boat?506:107);
            var air=new Chamber(rail?936:boat?1278:1743,rail?898:boat?1523:2260);
            int delay=rail?12720:boat?16176:7512, next=2310, axle=0;
            float phase=0, grain=0, pulse=0, reflection=0;
            for(int i=0;i<wave.Length;i++)
            {
                float t=i/(float)Rate, n=noise.Next();
                grain+=(n-grain)*.003f;
                float hiss=air.Tick(n), direct;
                if(rail || boat)
                {
                    float pressure=rail?Swell(t,.36f,.23f,2.29f,.38f):Swell(t,.19f,.61f,2.76f,.71f);
                    phase+=Tau*(rail?341:114)*(.947f+.058f*pressure+.039f*grain-.009f*t)/Rate;
                    if(rail)
                    {
                        // Pairs of wheels hitting the joints below the whistle.
                        float hit=0;
                        if(i==next)
                        {
                            hit=.74f+.2f*n;
                            next+=(int)(Rate*((axle++%2==0?.116f:.421f)+.009f*t));
                        }
                        float roll=frame.Tick(hit+.011f*n)+edge.Tick(.62f*hit+.004f*n);
                        float jet=MathF.Sin(phase)+.31f*MathF.Sin(2.013f*phase)+.15f*hiss;
                        direct=roll+pressure*(.87f+grain)*jet;
                    }
                    else
                    {
                        // A worn diaphragm buzzes over the breaking wake.
                        if(n>.998f) pulse=.54f;
                        pulse*=.991f;
                        float wake=frame.Tick(.023f*n)+edge.Tick(.26f*n*pulse)+.046f*hiss;
                        float horn=MathF.Sin(phase)+.55f*MathF.Sin(2*phase)+.37f*MathF.Sin(3.008f*phase);
                        direct=wake*(.87f+3*grain)+pressure*horn;
                    }
                }
                else
                {
                    // Insulators slip against the wire. Arcs break through
                    // the mains hum as the suspended buildings swing back.
                    float pull=Swell(t,.15f,.54f,1.89f,.83f)+.77f*Swell(t,2.03f,.8f,3.75f,.43f);
                    phase+=(32+73*pull+92*grain)/Rate;
                    if(phase>=1) phase--;
                    float strain=pull*n*(.1f+MathF.Max(0,1-5*phase));
                    if(n>.9994f) pulse=.41f;
                    pulse*=.996f;
                    float wire=frame.Tick(strain*.24f)+edge.Tick(strain*.14f);
                    float hum=MathF.Sin(Tau*100*t)+.48f*MathF.Sin(Tau*201*t);
                    direct=wire+(.23f+grain)*hum+hiss*(.023f+pulse);
                }
                reflection+=.13f*((i>=delay?wave[i-delay]:0)-reflection);
                wave[i]=Swell(t,0,.31f,4.5f,1.24f)*(direct+.37f*reflection);
            }
            return Finish(wave,.12f);
        }

        // Dispatch keys use mechanical clicks, a receipt stamp, relay chirps
        // and filtered radio static. The pump gets discrete hose gurgles.
        public static float[] Cue(string kind)
        {
            if(kind=="step") return Footfall();
            if(kind=="bell")
            {
                // A single struck ferry bell, with slow beats from the split
                // casting and a quieter reflection off the lock wall.
                var wave=new float[Rate*6];
                for(int i=0;i<wave.Length;i++)
                {
                    float t=i/(float)Rate;
                    float low=MathF.Sin(Tau*173*t)+.47f*MathF.Sin(Tau*173.68f*t);
                    float high=MathF.Sin(Tau*406*t)+.49f*MathF.Sin(Tau*611*t);
                    float toll=low*MathF.Exp(-t*.88f)+high*MathF.Exp(-t*1.94f);
                    wave[i]=MathF.Min(1,t*83)*toll+(i>Rate/3?.19f*wave[i-Rate/3]:0);
                }
                return Finish(wave,.076f);
            }
            var (hz,decay,noise,ring,repeats,spacing)=kind switch
            {
                "key" => (252,91,1.18f,1040,1,0f),
                "purchase" => (490,23,.6f,2340,2,.103f),
                "accept" => (865,37,.1f,2200,2,.064f),
                "paid" => (1404,14,.31f,3410,3,.068f),
                "error" => (152,14,.65f,355,1,0f),
                "fuel" => (213,25,.9f,480,7,.089f),
                "cache" => (716,21,.86f,1701,3,.044f),
                "radio" => (1230,8,2.98f,1680,1,0f),
                "warning" => (968,13,.04f,1920,2,.20f),
                "gear" => (131,30,.84f,479,2,.046f),
                "impact" => (76,12,1.25f,427,1,0f),
                "start" => (172,13,1.1f,857,4,.087f),
                "air" => (645,11,3.0f,2943,1,0f),
                "counter" => (1501,167,1.96f,3512,1,0f),
                _ => (179,24,.74f,415,1,0f)
            };
            var random=new Noise((uint)hz);
            int tail=(int)(Rate*5f/decay);
            var samples=new float[tail+(int)(spacing*Rate*(repeats-1))];
            float fade=MathF.Exp(-decay/(float)Rate);
            bool hiss=kind=="air";
            float strength=kind switch
            {
                "air" => 0, "gear" or "counter" => .36f, "start" => .61f, _ => 1
            };
            for(int n=0;n<repeats;n++)
            {
                int start=(int)(spacing*Rate*n);
                float env=.85f+.15f*random.Next();
                float tone=hz*(kind=="fuel" ? 1+.32f*random.Next() : 1);
                var metal=new Chamber(ring,kind=="radio"?690:decay*(hiss?40:8));
                for(int i=0;i<tail;i++)
                {
                    float t=i/(float)Rate;
                    float strike=MathF.Min(t*(hiss?54:1500),1)*env;
                    float grain=random.Next()*noise;
                    float knock=strength*MathF.Sin(Tau*t*tone*(kind=="fuel"?1+1.7f*t:1));
                    float grit=metal.Tick(grain*.13f);
                    if(kind=="radio")
                    {
                        knock*=MathF.Min(1,MathF.Max(0,(.064f-t)*210));
                        grit*=1+.52f*MathF.Sin(123*t)+.31f*MathF.Sin(495*t);
                    }
                    samples[start+i]+=strike*(knock+.19f*grain+grit*(.4f+.6f*env));
                    env*=fade;
                }
            }
            return Finish(samples,.128f);
        }
    }
}
