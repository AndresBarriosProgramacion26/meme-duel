Shader "MemeDuel/PropDepth"
{
    Properties {
        _Color("Depth",Color)=(1,1,1,1)
        [HideInInspector]_Kind("Mode",Float)=0
    }
    SubShader {
        Pass {
            Cull Off ZTest Always ZWrite Off
            ColorMask R
            Blend One One
            BlendOp Min
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4x4 _OrnamentToLight;
            struct Data {float4 p:SV_POSITION;float z:TEXCOORD0;};
            Data vert(float4 v:POSITION){
                Data o;
                float3 q=mul(_OrnamentToLight,mul(unity_ObjectToWorld,v)).xyz;
                o.p=float4(q.xy,.5,1.);
                #if UNITY_UV_STARTS_AT_TOP
                o.p.y=-o.p.y;
                #endif
                o.z=.5+.5*q.z;
                return o;
            }
            float frag(Data i):SV_Target{return i.z;}
            ENDCG
        }
    }
}