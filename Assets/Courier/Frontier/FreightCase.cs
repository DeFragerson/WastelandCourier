using UnityEngine;

namespace Courier
{
    // Collisions are measured per package. Suspension travel and ordinary
    // stacking contacts are below the threshold. A hard landing leaves a mark.
    public sealed class FreightCase : MonoBehaviour
    {
        Career run;
        int index;
        float next;
        GameObject[] straps;

        internal void Setup(Career owner,OutpostLife shop,int number)
        {
            run=owner;
            index=number;
            straps=Yard.Straps(shop,GetComponent<Rigidbody>(),number+1);
        }

        internal void Mark(Freight job,bool inHand=false)
        {
            for(int i=0;i<straps.Length;i++) straps[i].SetActive(i==(int)job.kind);
            name=$"{job.title} / {index+1}";
            GetComponent<Rigidbody>().mass=job.Mass(index);
            // Continue seats the driver. Allow a case that was in the air
            // in their hands to settle before enabling impact damage.
            next=Time.time+(inHand?2f:.45f);
        }

        void OnCollisionEnter(Collision hit)
        {
            if(!run || Time.time<next || run.Data.load==null || hit.contactCount==0) return;
            float speed=Mathf.Abs(Vector3.Dot(hit.relativeVelocity,hit.GetContact(0).normal));
            bool glass=run.Data.load.kind==FreightClass.Fragile;
            float excess=speed-(glass?2.7f:3.8f);
            if(excess<=0) return;
            next=Time.time+.55f;
            var health=run.Data.integrity;
            health[index]=Mathf.Max(0,health[index]-excess*(glass?8:4.5f));
            if(excess>1) run.Notify($"impact   /   case {index+1}   {health[index]:0}% intact","warning");
        }
    }
}
