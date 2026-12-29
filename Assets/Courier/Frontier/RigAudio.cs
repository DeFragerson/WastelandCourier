using System.Collections.Generic;
using Ezereal;
using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // The truck lives in 3D so its idle falls away when the courier walks
    // down the road. Radio, wind and boots travel with the listener.
    sealed class RigAudio
    {
        readonly GameObject source;
        readonly AudioSource diesel, valves, tires, gravel, skid, spray, wind, drum, cab, boots, radio, counter;
        readonly Dictionary<string,AudioClip> clips=new();
        readonly System.Random random=new(908);
        readonly PlayerState player;
        // In Basin.Sites order, relative to the origins in Yard.Settlement.
        // Keep one stationary emitter for whichever works the listener is near.
        readonly Vector3[] works={
            new(-28.25f,1.4f,39), new(-7.94f,9.97f,9.67f), // wagon coupling, steam main
            new(11.12f,1.5f,5.94f), new(-30,1.3f,13.79f), // receiver, shop bench
            new(-13,1.25f,-20), new(-15,2.19f,18.64f),    // tea stall, pump header
            new(-17,2.4f,14), new(20,1.2f,34),            // ward tent, first sluice
            new(-18.5f,3.2f,18), new(-27,2.7f,-16)         // dish drive, launch rigging
        };
        readonly AudioSource yard, echo;
        readonly AudioClip[] echoes;
        float checkTime, workTime;
        int district=-1;
        Vector3 last;
        float revs=.85f, shift, brake, bump, stride, descent, exposure;
        int ratio;
        bool initialized, running, walking, winch;
        AutomaticGears gear;
        string held;
        float anomaly, warningDelay;

        public RigAudio(Transform parent,PlayerState courier)
        {
            player=courier;
            source=new GameObject("Diesel, road and field radio");
            source.transform.SetParent(parent,false);
            source.transform.localPosition=new(0,.85f,.2f);
            valves=Loop("Valves",RigSoundBank.Diesel(false));
            diesel=Loop("Exhaust",RigSoundBank.Diesel(true));
            tires=Loop("Tire hum",RigSoundBank.Wash("road"));
            gravel=Loop("Gravel",RigSoundBank.Wash("gravel"));
            skid=Loop("Slip",RigSoundBank.Wash("slide"));
            spray=Loop("Wheel spray",RigSoundBank.Wash("water"));
            wind=Loop("Wind",RigSoundBank.Wash("wind"),false);
            drum=Loop("Winch",RigSoundBank.Reel());
            cab=Source(true);
            boots=Source(false);
            counter=Source(false);
            radio=Source(false);
            radio.ignoreListenerPause=true;
            foreach(string cue in new[]{"purchase","accept","paid","error","fuel","cache","radio","warning",
                    "gear","impact","step","start","air","counter","bell"})
                Clip(cue,RigSoundBank.Cue(cue));
            yard=Source(true,new GameObject("District works"));
            yard.rolloffMode=AudioRolloffMode.Linear;
            yard.maxDistance=72;
            yard.priority=165;
            for(int i=0;i<works.Length;i++) Clip(Basin.Sites[i].name,RigSoundBank.Work(i));
            echo=Source(true,new GameObject("Night sightings"));
            echo.rolloffMode=AudioRolloffMode.Linear;
            echo.maxDistance=280;
            echo.minDistance=40;
            echoes=new[]{
                Clip("Freight whistle",RigSoundBank.Echo(0)),
                Clip("Fog signal",RigSoundBank.Echo(1)),
                Clip("High wires",RigSoundBank.Echo(2))
            };
            // Start after assembly so both diesel timbres stay in phase.
            double startAt=AudioSettings.dspTime+.07;
            foreach(var channel in source.GetComponents<AudioSource>())
                if(channel.loop) channel.PlayScheduled(startAt);
        }

        AudioSource Source(bool spatial,GameObject origin=null)
        {
            var channel=(origin??source).AddComponent<AudioSource>();
            channel.playOnAwake=false;
            channel.spatialBlend=spatial?1:0;
            channel.dopplerLevel=0;
            channel.minDistance=7;
            channel.maxDistance=94;
            return channel;
        }

        AudioClip Clip(string key,float[] data) => clips[key]=RigSoundBank.Clip(key,data);

        AudioSource Loop(string key,float[] data,bool spatial=true)
        {
            var channel=Source(spatial);
            channel.clip=Clip(key,data);
            channel.loop=true;
            channel.volume=0;
            return channel;
        }

        public void SetEffects(bool winching,float intensity)
        {
            winch=winching;
            anomaly=Mathf.Clamp01(intensity);
        }

        float Vary() => .9f+.2f*(float)random.NextDouble();

        public void Echo(int id,Vector3 position)
        {
            if((uint)id>=echoes.Length) return;
            echo.transform.position=position;
            echo.volume=string.IsNullOrEmpty(player.vehicleId)?.28f:.4f;
            echo.clip=echoes[id];
            echo.Play();
        }

        void District(float speed)
        {
            float now=Time.time;
            if(now<checkTime) return;
            checkTime=now+.4f;
            int id=Basin.NearestSite(Basin.XZ(player.position));
            var site=Basin.Sites[id];
            var point=site.Center+works[id];
            if((point-player.position).sqrMagnitude>64*64)
            {
                district=-1;
                return;
            }
            if(district!=id)
            {
                district=id;
                workTime=now+2+3*(float)random.NextDouble();
            }
            // Leave the radio and mechanical cues clear. A passing truck
            // hears much less of the yard than a courier walking through it.
            if(now<workTime || speed>8 || winch || radio.isPlaying || yard.isPlaying || echo.isPlaying) return;
            yard.transform.position=point;
            yard.pitch=Vary();
            yard.volume=(walking?.29f:.14f)*Vary();
            yard.clip=clips[site.name];
            yard.Play();
            workTime=now+(walking?8:15)*(1+(float)random.NextDouble());
        }

        static void Mix(AudioSource loop,float pitch,float gain,float t)
        {
            loop.pitch=pitch;
            loop.volume=Mathf.Lerp(loop.volume,gain,t);
        }

        public void Impact(float severity)
        {
            if(bump>0) return;
            cab.PlayOneShot(clips["impact"],Mathf.Clamp(severity*.13f,.12f,1));
            bump=.22f;
        }

        public void Chime(string cue)
        {
            // Multiple cases can take a knock on the same physics step.
            if(cue=="warning")
            {
                if(Time.unscaledTime<warningDelay) return;
                warningDelay=Time.unscaledTime+.56f;
            }
            if(clips.TryGetValue(cue,out var clip))
                radio.PlayOneShot(clip,cue is "warning" or "radio" ? .32f : .52f);
        }

        public void Drive(EzerealCarController driver,float speed,float thrust,float slip,
            bool grounded,int surface,Weather sky,float water,float shock,float dt)
        {
            bool started=driver.isStarted, onFoot=!driver.enabled;
            if(initialized)
            {
                if(running!=started) cab.PlayOneShot(clips[started?"start":"air"],.43f);
                if(gear!=driver.currentGear) cab.PlayOneShot(clips["gear"],.49f);
                if(walking!=onFoot) cab.PlayOneShot(clips["impact"],.46f);
                // Don't carry a long in-cab interval into a short visit on foot.
                if(onFoot && !walking && workTime>Time.time+10) workTime=Time.time+9*Vary();
            }
            initialized=true;
            running=started;
            gear=driver.currentGear;
            walking=onFoot;
            District(speed);

            // Automatic ratios are acoustic only. Hysteresis avoids repeated
            // shifts around the crest of a hill or while crawling in a rut.
            int before=ratio;
            shift-=dt;
            if(!running || gear!=AutomaticGears.Drive) ratio=0;
            else if(shift<0)
            {
                if(ratio<4 && speed>4.8f+4*ratio) ratio++;
                if(ratio>0 && speed<4*ratio-.7f) ratio--;
                if(ratio!=before)
                {
                    shift=.32f;
                    cab.PlayOneShot(clips["gear"],.19f);
                }
            }
            float load=Mathf.Clamp01(thrust*(shift>.17f?.36f:1));
            float wheels=gear==AutomaticGears.Neutral ? 0 : Mathf.Clamp01(speed/(5+ratio*4));
            float pitch=running ? .85f+wheels*.95f+.42f*load+.1f*Mathf.Clamp01(slip) : .52f;
            float t=1-Mathf.Exp(-11*dt);
            revs=Mathf.Lerp(revs,pitch,t);
            Mix(valves,revs,running?.22f*(1-load):0,t);
            Mix(diesel,revs,running?.12f+.37f*load:0,t);
            float travel=grounded?Mathf.Clamp01(speed/15):0;
            float grit=Mathf.Clamp01(surface*.55f);
            Mix(tires,.70f+travel*.63f,travel*(.22f+.07f*sky.rain)*(1-.54f*grit),t);
            Mix(gravel,.76f+travel*.51f,Mathf.Sqrt(travel)*grit*.23f*(1-water),t);
            Mix(spray,.74f+travel*.32f,Mathf.Sqrt(travel)*(.06f*sky.rain+.31f*water),t);
            float scrub=Mathf.InverseLerp(.24f,.79f,slip)*Mathf.Clamp01(speed/3);
            Mix(skid,.85f+.24f*travel,.31f*scrub*(1-.72f*water),t);
            float gust=.025f*Mathf.Sin(Time.time*.37f)+.011f*Mathf.Sin(Time.time*.16f);
            Mix(wind,.78f+.27f*sky.rain+gust,.078f+.09f*sky.rain+.035f*travel+.07f*sky.Storm+gust,t*.25f);
            Mix(drum,.93f+.11f*load,winch?.39f:0,t);
            bump-=dt;
            if(grounded && shock>1.4f) Impact(shock*.82f);
            if(!walking && driver.frontLeftWheelCollider.brakeTorque>80) brake+=dt;
            else
            {
                if(brake>.36f && !walking) cab.PlayOneShot(clips["air"],.22f);
                brake=0;
            }
            // A quiet detector at the edge accelerates to a dense crackle.
            if(anomaly<=0) exposure=0;
            else if((exposure-=dt*(.42f+23*anomaly*anomaly))<=0)
            {
                exposure=.14f+1.72f*(float)random.NextDouble();
                counter.pitch=Vary();
                counter.PlayOneShot(clips["counter"],.23f+.34f*anomaly);
            }
        }

        public void Walk()
        {
            Vector3 step=player.position-last;
            last=player.position;
            step.y=0;
            float distance=step.magnitude;
            if(player.vehicleId!="" || distance>1.2f)
            {
                held="";
                stride=descent=0;
                return;
            }
            if(held!=player.heldCargoId)
            {
                held=player.heldCargoId;
                boots.PlayOneShot(clips["gear"],.20f);
            }
            if(!player.grounded) { descent=player.verticalSpeed; return; }
            if((stride+=distance)>1.59f || descent< -3.5f)
            {
                boots.pitch=Vary();
                boots.PlayOneShot(clips["step"],descent< -3.5f?.55f:.29f);
                stride=0;
            }
            descent=0;
        }

        public void Dispose()
        {
            if(echo) CoreUtils.Destroy(echo.gameObject);
            if(yard) CoreUtils.Destroy(yard.gameObject);
            CoreUtils.Destroy(source);
            foreach(var clip in clips.Values) CoreUtils.Destroy(clip);
        }
    }
}
