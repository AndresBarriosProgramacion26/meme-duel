Shader "MemeDuel/Lightwell" {
    Properties {
        _Color("Accent",Color)=(1,1,1,1)
        [HideInInspector]_Kind("Mode",Float)=0
    }
    SubShader {
        Tags { "Queue"="Geometry+12" "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct App {float4 p:POSITION;float2 uv:TEXCOORD0;};
            struct Data {float4 p:SV_POSITION;float2 space:TEXCOORD0;};
            half3 _Color;
            Data vert(App i){
                Data o;o.p=UnityObjectToClipPos(i.p);
                o.space=80.*(i.uv-.5);return o;
            }
            half4 frag(Data i):SV_Target {
                float r=length(i.space);
                float spacing=max(.003,fwidth(r));
                float g=1./(1.+r*r*.27);
                float edge=abs(frac(r/1.3)-.5)*1.3;
                float ring=(1.-smoothstep(.001,spacing+.004,edge))*saturate(.026/spacing);
                float2 tile=abs(frac(i.space*1.97)-.5);
                float marks=(1.-smoothstep(.017,.017+spacing*2.,length(tile)))*saturate(.04/spacing);
                half3 color=half3(.002,.004,.015)+half3(.011,.017,.043)*g;
                color+=_Color*(.046*g*g+.042*marks*g+.014*ring*g);
                color*=1.-.63/(1.+7.*r*r);
                half3 sky=half3(.015686,.035294,.117647);
                #ifndef UNITY_COLORSPACE_GAMMA
                sky=half3(.001214108,.002731743,.012983032);
                #endif
                return half4(lerp(color,sky,smoothstep(6.,10.,r)),1.);
            }
            ENDCG
        }
    }
}