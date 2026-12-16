Shader "MemeDuel/Enamel"
{
    Properties {
        _Color("Pigment",Color)=(1,1,1,1)
        _Emission("Glow",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Emission;
            struct Input {float4 v:POSITION; float3 n:NORMAL;};
            struct Output {float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 worldPt:TEXCOORD1;};
            Output vert(Input v) {
                Output o;
                o.pos=UnityObjectToClipPos(v.v);
                o.normal=UnityObjectToWorldNormal(v.n);
                o.worldPt=mul(unity_ObjectToWorld,v.v).xyz;
                return o;
            }
            half4 frag(Output i):SV_Target {
                float3 n=normalize(i.normal);
                half3 v=normalize(_WorldSpaceCameraPos-i.worldPt);
                half3 l=normalize(float3(-.51,.78,-.36));
                half t=saturate(dot(n,l));
                half reflection=pow(saturate(dot(n,normalize(v+l))),29);
                half rim=pow(1.-saturate(dot(n,v)),3.8);
                half3 pigment=_Color.rgb;
                half3 surface=pigment*(.44+.72*t) + reflection*.145 + rim*half3(.07,.123,.173);
                surface+=.1*pow(saturate(dot(n,normalize(float3(.52,.33,.77)))),4)*half3(.48,.68,1);
                return half4(lerp(surface,pigment*(1.08+reflection*.25),_Emission),1);
            }
            ENDCG
        }
    }
}