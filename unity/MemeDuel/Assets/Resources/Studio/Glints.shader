Shader "MemeDuel/Glints"
{
    Properties {
        _Color("Colour",Color)=(1,1,1,1)
        _Flight("Seconds, width, height, base",Vector)=(0,1,1,0)
        [HideInInspector]_Kind("Variant",Float)=0
    }
    SubShader {
        Tags {"RenderType"="Opaque" "Queue"="Geometry+8"}
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Flight;
            half3 _Color;
            struct App {float3 p:POSITION;float3 seed:TEXCOORD0;};
            struct Data {float4 p:SV_POSITION;half3 c:COLOR;};
            Data vert(App i){
                Data o;
                float t=saturate((_Flight.x-.18*i.seed.y)/(.3+.27*i.seed.z));
                float2 v=float2(cos(i.seed.x),sin(i.seed.x));
                float3 offset=float3(v.x,0,v.y)*(.19+t*(.66+.28*i.seed.y))*_Flight.y;
                offset.y=_Flight.w+4*t*(1-t)*(.48+.5*i.seed.y)*_Flight.z;
                float s=.045*min(saturate(t*10),saturate(2-2*t));
                float3 p=i.p;
                p.xy=float2(p.x*v.x-p.y*v.y,p.y*v.x+p.x*v.y);
                o.p=UnityObjectToClipPos(float4(offset+p*s,1.));
                o.c=lerp(_Color,half3(1.,1.,.92),saturate(.22+i.seed.z*.57+i.p.y*.26));
                return o;
            }
            half4 frag(Data i):SV_Target{return half4(i.c,1.);}
            ENDCG
        }
    }
}
