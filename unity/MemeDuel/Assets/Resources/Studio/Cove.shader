Shader "MemeDuel/Cove"
{
    Properties {
        _Color("Far rail",Color)=(1,.22,.5,1)
        _Near("Near rail",Color)=(.18,.97,.85,1)
        _LanternNear("Near theme",Float)=0
        _LanternFar("Far theme",Float)=0
        _Drift("Light position",Vector)=(0,1,0,0)
        [HideInInspector] _Kind("Material variant",Float)=0
    }
    SubShader
    {
        // The mat and the Blender hull occlude the middle. Only shade the exposed recess.
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color,_Near;
            half _LanternNear,_LanternFar;
            float4 _Drift;
            struct App {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct Data {float4 pos:SV_POSITION; float3 deck:TEXCOORD0;};
            Data vert(App v){
                Data o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.deck.xy=(v.uv-.5)*float2(48.,28.);
                // The floor is one metre below the mat. Project the seam along the
                // actual view ray so the two seats switch theme at the same pixel.
                float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1.)).xyz;
                o.deck.z=o.deck.y+(eye.z*28.-o.deck.y)/max(eye.y,1.);
                return o;
            }

            float falloff(float d){return rcp(1.+d*d);}
            float band(float d,float radius,float aa){
                return 1.-smoothstep(radius-aa,radius+aa,abs(d));
            }
            // The skyline, roofs, coral and orbital stations are physical
            // scenery. Leave a recessed surface to catch the reflected light.
            half3 recess(float u,float d,half style,half3 accent){
                float reflection=falloff((d-.68)*2.2);
                float2 wave=sin(float2(3.2*u+1.4*d,8.1*d-.98*u)+_Drift.xy*.7);
                float ripple=1.-abs(.62*wave.x+.38*wave.y);
                float gleam=ripple*ripple*ripple;
                float strip=falloff((d-.79+.08*wave.x)*10.);
                half3 c;
                UNITY_BRANCH if(style<.5){
                    // Diffuse underglow through blue glass.
                    c=half3(.003,.008,.037)+half3(.032,.009,.079)*reflection;
                    c+=accent*(.013*gleam+.026*strip);
                }else if(style<1.5){
                    // Long broken gold reflections on the canal.
                    float lights=falloff((frac(u*1.39+.041*wave.y)-.5)*4.1);
                    c=half3(.014,.009,.023)+half3(.059,.012,.009)*reflection;
                    c+=half3(.161,.069,.014)*lights*(.11+.89*gleam)*reflection;
                }else if(style<2.5){
                    // Sunlit shallow water over a darker reef shelf.
                    c=half3(.001,.014,.032)+half3(.001,.063,.069)*reflection;
                    c+=half3(.021,.093,.089)*gleam*gleam*reflection;
                }else{
                    // Distant amethyst glow beneath the landing lights.
                    c=half3(.013,.005,.043)+half3(.064,.013,.115)*reflection;
                    c+=accent*(.063*strip+.021*gleam*reflection);
                }
                return c;
            }

            half4 frag(Data i):SV_Target {
                float2 p=i.deck.xy;
                float2 v=abs(p-float2(0.,.46));
                float d=max(max(v.x-9.75,v.y-5.52),(v.x+v.y-13.80)*.707107);
                // Bend the light along a continuous perimeter coordinate.
                float2 elbow=v-float2(8.28,4.05);
                float2 bend=max(elbow,0.);
                float a=bend.x/max(.001,bend.x+bend.y);
                a+=.84*a*(1.-a)*(a-.5);
                float run=min(v.x,8.28)+2.94*a+max(-elbow.y,0.);
                float aa=clamp(.60*fwidth(d),.007,.048);
                float halfWidth=max(.009,fwidth(i.deck.z));
                float farSeat=smoothstep(-halfWidth,halfWidth,i.deck.z);
                half3 accent=lerp(_Near.rgb,_Color.rgb,farSeat);
                half kind=lerp(_LanternNear,_LanternFar,step(0.,i.deck.z));
                half3 panel=recess(run,d,kind,accent);
                float rim=band(d-.103,.012,aa);
                float glow=.033*falloff((d-.119)*15.);
                float ao=smoothstep(.006,.32,d);
                half3 c=panel*(.15+.85*ao)+accent*(glow+.105*rim)*smoothstep(.01,.14,d);
                c*=1.-.86*smoothstep(1.52,2.89,d);
                float mixed=saturate(abs(_LanternNear-_LanternFar));
                c*=1.-.78*band(i.deck.z,.033,halfWidth)*mixed*(1.-smoothstep(.19,.85,d));
                half3 sky=half3(.015686,.035294,.117647);
                #ifndef UNITY_COLORSPACE_GAMMA
                sky=half3(.001214108,.002731743,.012983032);
                #endif
                // The divider ends at the physical rail. Outside it, fade both
                // reflections towards the same night sky well before the horizon.
                float joint=1.-smoothstep(.0,.035+max(0.,d)*.46,abs(i.deck.z));
                float haze=max(smoothstep(2.72,6.,d),mixed*joint*smoothstep(.2,.82,d));
                return half4(lerp(c,sky,haze),1.);
            }
            ENDCG
        }
    }
}
