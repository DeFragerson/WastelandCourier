#ifndef COURIER_PRINT_PALETTE
#define COURIER_PRINT_PALETTE

// Quantize after lighting, in display space. Anchor the pattern to the
// destination pixels, including the separate terminal render target.
float3 OrderedInk(float3 rgb, float2 pixel, float level)
{
    if(level<.5) return rgb;
    static const float bayer[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
    uint2 p=uint2(pixel)&3u;
    float d=(bayer[p.x+p.y*4u]+.5)/16.0;
    float steps=level<1.5 ? 48 : (level<2.5 ? 34 : 21);
    float mixAmount=level<1.5 ? .55 : (level<2.5 ? .84 : 1);
    return lerp(rgb,floor(rgb*steps+d)/steps,mixAmount);
}

#endif
