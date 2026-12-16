#ifndef MD_ORNAMENT_RELIEF
#define MD_ORNAMENT_RELIEF
float4x4 _OrnamentToLight;
sampler2D _OrnamentMap;
float _OrnamentTexel;

float3 MDLightSpace(float3 world){
    return .5+.5*mul(_OrnamentToLight,float4(world,1.)).xyz;
}
half MDLightTap(float2 uv,float current){
    float sampled=tex2Dlod(_OrnamentMap,float4(uv,0.,0.)).r;
    return step(sampled,current);
}
// Bilinearly combine four comparisons, rather than filtering raw depths.
// Nearest-metre projection and slope bias are shared by both receivers.
half MDRelief(float3 p,half cosine){
    half result=0;
    float span=max(abs(p.x-.5),abs(p.y-.5));
    // Outside the light volume the clear value is not an occluder. Keep
    // a narrow falloff so rotating the display never exposes a square edge.
    UNITY_BRANCH if(_OrnamentTexel>0.&&span<.495&&p.z>0.&&p.z<1.){
        float dx=_OrnamentTexel;
        float z=p.z-dx*(.65+2.35*(1.-cosine));
        float2 f=frac(p.xy/dx-.5);
        float2 base=p.xy-f*dx;
        half low=lerp(MDLightTap(base,z),MDLightTap(base+float2(dx,0.),z),f.x);
        half high=lerp(MDLightTap(base+float2(0.,dx),z),MDLightTap(base+dx,z),f.x);
        result=lerp(low,high,f.y)*saturate((.495-span)*21.);
    }
    return result;
}
#endif
