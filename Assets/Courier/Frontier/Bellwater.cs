using UnityEngine;
using static Courier.Enamel;

namespace Courier
{
    // The old ferry appears for seven in-game minutes. A stamped envelope
    // holds that window open for the entire drive, regardless of the forecast.
    public sealed partial class Career
    {
        internal static readonly Vector2 Mailbox=new(1042,-1080);
        GameObject village;
        float tide;
        bool toll;
        internal bool Crossing=>OnTask && Data.load.task==FieldTask.Crossing;
        internal bool CloseToPost=>(Here-Mailbox).sqrMagnitude<4.5f*4.5f;
        internal bool ClockStopped=>tide>.82f;

        Freight NextJob()=>DispatchBook.Chapter(Data.chapter) ?? (Data.returned?null:LastPost());

        internal Freight LastPost()
        {
            var order=DispatchBook.Order(9,Data.quiet?6:0,2,FreightClass.Sealed,"the last post",
                "Mara hands you two sacks and a ticket stamped 11:17. Turn south off the A5 onto the flooded road. Park at the clock tower. Walk to the green post box for the final letter.",
                Data.quiet?
                    "Ada knows the handwriting. In the envelope is a pressed marsh flower. She keeps it by the window, where the last ferry can see it.":
                    "Nell finds a roll of film in the envelope. The crew gathers in the darkroom. Someone on the other bank took a picture of us all.",false);
            order.task=FieldTask.Crossing;
            order.length=FieldDistance(order);
            order.pay=390+Mathf.RoundToInt(order.length*.08f);
            return order;
        }

        void RaiseVillage(OutpostLife signs)
        {
            village=Yard.Bellwater(signs,world);
            Yard.FerryLights(signs,village.transform);
            village.SetActive(false);
        }

        void Tide(bool travel)
        {
            float distance=Vector2.Distance(Here,Mailbox);
            double t=Game.State.climate.hour*60;
            bool ticket=Data.load?.task==FieldTask.Crossing;
            bool visible=ticket || (!Data.quiet && t>=677 && t<684) || (village.activeSelf && distance<220);
            if(visible!=village.activeSelf) village.SetActive(visible);
            if(!visible || distance>370) toll=false;
            if(visible && distance<245 && !toll && travel)
            {
                toll=true;
                Rig.Chime("bell");
                Broadcast(Crossing?"last post   /   stop under the clock. bring empty hands to the green box.":
                    "ferry channel   /   time check 11:17. next crossing 11:17.");
            }
        }

        void UpdateTide()
        {
            float radius=Vector2.Distance(Here,Mailbox);
            float target=village.activeSelf?Mathf.InverseLerp(331,125,radius):0;
            tide=Mathf.MoveTowards(tide,target,Time.deltaTime*.55f);
            Game.Weather.Echo=Mathf.SmoothStep(0,1,tide);
        }
    }

    internal sealed partial class Yard
    {
        internal static void FerryLights(OutpostLife shop,Transform parent)
        {
            // Mooring poles in the shallows are reflections, too.
            var y=new Yard(shop,parent,"The seven minutes",parent.InverseTransformPoint(Basin.Nodes[37]),
                Quaternion.Inverse(parent.rotation));
            for(int i=0;i<11;i++)
            for(int s=-1;s<=1;s+=2)
            {
                float z=97+i*19, x=s*(4.15f+.16f*Mathf.Sin(i*23));
                float h=Landscape.Height(1050+x,-1080+z)+19.35f;
                y.Box(Navy,x,h+.73f,z,.17f,1.77f,.17f);
                y.Box(Paper,x,h+.73f,z,.18f,.25f,.18f);
                y.Glow(Ice,x,h+1.47f,z,.36f,.36f,.36f);
                y.Box(Teal,x,h+1.70f,z,.46f,.11f,.46f);
                y.Glow(Mint,x,h+.038f,z,.28f,.04f,1.78f);
            }
            y.Finish();
        }
    }
}
