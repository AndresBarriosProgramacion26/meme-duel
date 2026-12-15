Shader "MemeDuel/BeamPath"
{
    Properties { _Color("Tint",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent+11" "RenderType"="Transparent" }
        ZWrite Off Cull Off Blend SrcAlpha One
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct App{float4 pos:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            struct Data{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
            Data vert(App v){ Data o; o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;o.color=v.color;return o; }
            half4 frag(Data i):SV_Target{
                half f=saturate(1.-abs(i.uv.y*2.-1.));
                return half4(i.color.rgb+f*f*f*f*.52,i.color.a*(f*f*.9+f*.1));
            }
            ENDCG
        }
    }
}