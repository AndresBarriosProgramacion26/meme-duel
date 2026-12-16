Shader "MemeDuel/Showroom"
{
    Properties {
        _Color("Active light",Color)=(0.16,0.76,0.96,1)
        _Stage("Centre, size, radius",Vector)=(0,0,1,1)
        [HideInInspector] _Kind("Variant",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "PropShadow.cginc"
            half4 _Color;
            float4 _Stage;
            struct App {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct Data {float4 pos:SV_POSITION;float2 plane:TEXCOORD0;float3 sun:TEXCOORD1;};
            Data vert(App v){
                Data o;
                float3 world=mul(unity_ObjectToWorld,v.pos).xyz;
                o.pos=UnityWorldToClipPos(world);
                o.plane=world.xz;
                o.sun=MDLightSpace(world);
                return o;
            }
            half4 frag(Data i):SV_Target {
                // Dim ceramic tiles in a curved sweep. Distances live on the
                // actual floor so the marker also works from the high view.
                float2 q=i.plane;
                float z=abs(q.y);
                float2 g=frac(q*6.25)-.5;
                float aa=clamp(fwidth(q.y)*5,.02,.25);
                float mark=(1.-smoothstep(.072-aa,.072+aa,length(g)))*saturate(1.-aa*3.9);
                float light=rcp(1.+.21*z*z);
                float edge=rcp(1.+.038*q.x*q.x);
                half3 hue=_Color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    hue=LinearToGammaSpace(hue);
                #endif
                half3 c=half3(.03137,.07451,.18824);
                c+=half3(.035,.077,.158)*light*edge;
                c+=half3(.083,.141,.254)*mark*light;
                float2 local=q-_Stage.xy;
                float r=length(local);
                float ring=abs(r-_Stage.w);
                float key=rcp(1.+.63*r*r);
                float2 segment=abs(local);
                float bevel=abs(segment.x-segment.y);
                float spec=saturate((bevel-.24)*12);
                float arc=spec*(1.-smoothstep(.004,.007+fwidth(r),ring));
                float narrow=rcp(1.+ring*ring*152.);
                c+=hue*(_Stage.z*(.063*key+.048*narrow+.275*arc));
                half shade=MDRelief(i.sun,.79);
                c*=1.-shade*half3(.47,.45,.35);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c=GammaToLinearSpace(c);
                #endif
                return half4(c,1.);
            }
            ENDCG
        }
    }
}
