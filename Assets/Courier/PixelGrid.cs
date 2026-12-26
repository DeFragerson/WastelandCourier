using UnityEngine;

namespace Courier
{
    // Store the vertical target rather than an index tied to a particular monitor.
    // 0 follows the current output, including live window size changes.
    public static class PixelGrid
    {
        static readonly int[] Heights={256,288,320,360,400,450,540,600,648,720,810,900,1080,1200,1440,1620,1800,2160,2880,3240,4320};

        public static Vector2Int Size(int width,int height,int target)
        {
            if(target<=0 || height<=target || width<=456 || height<=256) return new Vector2Int(width,height);
            // Keep the lowest grid available at any aspect. Other presets favour
            // square pixels. Projection and gameplay always use the full viewport.
            int w=target==256 ? 456 : Mathf.Max(456,Mathf.RoundToInt(width*(target*.5f)/height)*2);
            return new Vector2Int(Mathf.Min(width,w),target);
        }

        public static int Step(int width,int height,int target,int direction)
        {
            if(width<=456 || height<=256) return 0;
            if(target<=0 || target>=height) target=direction>0?0:height;
            if(direction>0)
            {
                foreach(int h in Heights) if(h>target && h<height) return h;
            }
            else
            {
                for(int i=Heights.Length-1;i>=0;i--) if(Heights[i]<target) return Heights[i];
            }
            return 0;
        }
    }
}
