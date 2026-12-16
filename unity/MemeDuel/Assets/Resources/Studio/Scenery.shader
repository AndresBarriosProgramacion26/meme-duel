Shader "MemeDuel/Scenery"
{
    Properties {
        _Color("Cabinet trim",Color)=(1,1,1,1)
        _Kind("Toy, arcade, canal",Float)=0
        _Response("Hover, contact, wave, source",Vector)=(0,0,-1,0)
        _Street("Unscaled swing, pointer segment",Vector)=(0,-1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "PropShadow.cginc"
            half4 _Color;
            float4 _Response,_Street;
            half _Kind;
            struct App {float4 p:POSITION; float3 n:NORMAL; half4 c:COLOR; float2 band:TEXCOORD0;};
            struct Data {
                float4 p:SV_POSITION;
                half3 n:TEXCOORD0;
                half3 view:TEXCOORD1;
                half4 paint:COLOR0;
                half3 light:TEXCOORD2;
                float3 sun:TEXCOORD3;
            };
            Data vert(App i){
                Data o;
                half3 c=i.c.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                half lit=step(.2,i.c.a);
                c=lerp(c,_Color.rgb,step(.85,i.c.a));
                half hover=_Response.x,hit=_Response.y;
                if(_Kind>.5){
                    float dist=abs(i.band.x-_Response.w);
                    float front=_Response.z-dist*.083;
                    float wave=saturate(1.-abs(front-.14)*4.1)*step(0.,_Response.z);
                    hover*=saturate(1.-abs(i.band.x-_Street.y));
                    hit=max(wave,_Response.y*saturate(1.-dist));
                    // The silk lights hang from a stationary hook. Motion is
                    // applied at the free end, in their own pivot coordinates.
                    if(_Kind>2.5&&lit>.5)
                        i.p.x+=max(0.,i.band.y)*(_Street.x*sin(i.band.x*1.12+1.)+.21*wave);
                    else if(_Kind>1.5&&lit>.5)
                        i.p.x+=min(0.,i.band.y)*(_Street.x*(.75+.25*sin(i.band.x*2.))+.35*wave);
                    c*=lerp(.59h,.72h,lit)+(.35h+1.0h*lit)*wave;
                }
                float3 w=mul(unity_ObjectToWorld,i.p).xyz;
                o.p=UnityWorldToClipPos(w);
                o.n=UnityObjectToWorldNormal(i.n);
                o.view=_WorldSpaceCameraPos-w;
                o.sun=MDLightSpace(w);
                o.paint=half4(c,lit);
                o.light=half3(hover,hit,saturate(i.band.y*3.8+.1));
                return o;
            }
            half4 frag(Data i):SV_Target {
                half3 n=normalize(i.n);
                half3 v=normalize(i.view);
                const half3 key=half3(-.48,.79,-.38);
                half sun=saturate(dot(n,key));
                half edge=1.-saturate(dot(v,n));
                half sheen=saturate(dot(normalize(key+v),n));
                half fill=saturate(dot(n,half3(.57,.32,.75)));
                half glint=pow(sheen,38.)*.27+pow(sheen,8.)*.062;
                half shade=0;
                UNITY_BRANCH if(_Kind<.5)shade=MDRelief(i.sun,sun);
                glint*=1.-shade*.92;
                half3 c=i.paint.rgb*(.335+.79*sun+.18*fill);
                c*=1.-half3(.54,.49,.40)*shade;
                c+=glint*half3(1.,.96,.90)+fill*fill*fill*half3(.013,.035,.069);
                c*=.87+.13*i.light.z;
                c=lerp(c,i.paint.rgb*1.10+glint*.35,i.paint.a*.83);
                half rim=edge*edge*edge;
                half power=i.light.x*.33+i.light.y*.77;
                c+=half3(.042,.086,.16)*rim;
                c+=power*(rim*.68+.017+.14*i.paint.a)*lerp(_Color.rgb,half3(1.,.96,.6),.42);
                c+=i.paint.rgb*power*(.28+.31*i.paint.a);
                return half4(c,1);
            }
            ENDCG
        }
    }
}
