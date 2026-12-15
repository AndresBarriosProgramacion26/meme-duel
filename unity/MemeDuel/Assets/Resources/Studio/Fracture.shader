Shader "MemeDuel/Fracture"
{
    Properties {
        _Color("Energy",Color)=(1,.5,.14,1)
        _Kind("Landing",Float)=0
        _Spin("Cosine and sine",Vector)=(1,0,0,0)
        _Extent("Reveal, opacity, heat, age",Vector)=(1,1,0,1)
        _Placement("Centre, scale, half",Vector)=(0,0,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color,_Extent,_Placement,_Spin;
            float _Kind;
            struct App { float4 pos:POSITION; float4 strip:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float4 strip:TEXCOORD0; float2 xy:TEXCOORD1; };
            Vary vert(App v) {
                Vary o;
                float t=saturate((_Extent.w-.018)*4.19);
                float lift=saturate((_Extent.w+.017)*18.)*(1.-t*t*.79);
                v.pos.y*=.42+.85*lift;
                o.pos=UnityObjectToClipPos(v.pos);
                float2 footprint=float2(dot(v.pos.xz,_Spin.xy),dot(v.pos.xz,float2(-_Spin.y,_Spin.x)));
                o.xy=_Placement.xy+footprint*_Placement.z;
                o.strip=v.strip;
                return o;
            }
            half4 frag(Vary i):SV_Target {
                float2 d=abs(i.xy);
                float limit=min(12.69-d.x-d.y,min(8.935-d.x,4.905-d.y));
                if(_Placement.w!=0)limit=min(limit,i.xy.y*_Placement.w-.023);
                float s=i.strip.x;
                float aa=clamp(fwidth(s)*.55,.016,.36);
                float p=_Extent.x-i.strip.y;
                float reveal=smoothstep(-.014,.035,p);
                clip(min(limit,reveal-.001));
                float v=i.strip.z;
                float heat=_Extent.z;
                if(s>7.)return half4(.0005,.001,.006,v*_Extent.y*reveal);
                if(s>1.5){
                    float surface=1.-smoothstep(3.,3.98,s);
                    float wall=smoothstep(4.,4.86,s);
                    float rim=(1.-saturate(surface+wall))*smoothstep(3.54,3.86,s);
                    float tone=i.strip.w;
                    float3 enamel=lerp(float3(.009,.012,.032),float3(.065,.105,.175),tone);
                    float3 tile=enamel*(.61+v*.63);
                    float3 glint=lerp(float3(.031,.047,.11),float3(.52,.762,.95),v*v);
                    float3 side=lerp(float3(.004,.004,.012),float3(.046,.08,.117),v);
                    float3 rock=tile*surface+glint*rim+side*wall*.68;
                    rock+=_Color.rgb*heat*(.045*surface+rim*.73+wall*.09);
                    rock+=float3(1.,.74,.37)*rim*heat*heat*.27;
                    return half4(rock,_Extent.y*reveal*(.85+.14*(1.-surface)));
                }
                float grain=sin(v*41.52)*sin(v*17.3);
                float ripple=.084*sin(v*8.1)+.043*grain;
                float fissure=abs(s+.06*sin(21.*v));
                float missing=(1.-_Kind)*_Extent.x;
                float width=.375+.13*missing+ripple;
                float trench=1.-smoothstep(width-aa,width+aa,fissure);
                float bevel=1.-smoothstep(width+.02-aa,width+.21+aa,fissure);
                float facing=saturate(.5+sign(s)*i.strip.w*.67);
                float facets=.57+.36*facing+.11*sin(floor(v*8.1)*71.);
                float margin=1.-smoothstep(.55,1.,fissure);
                float front=1.-smoothstep(.04,.36,p);
                float hot=saturate(heat*(.68+front+.29*grain));
                float seam=1.-smoothstep(.012,.13+aa,abs(s-.138*sin(v*9.3)));
                float3 lip=lerp(float3(.021,.038,.088),float3(.415,.655,.93),facing*facing*facets);
                float3 rock=lerp(float3(.002,.003,.015),lip,bevel);
                rock=lerp(rock,float3(.0012,.0018,.006),trench);
                // Cool spalled edges survive after the impact light fades.
                // Very low LP exposes hot patches beneath the darkest cuts.
                float heatLine=smoothstep(.19,.95,missing)*smoothstep(-.45,.59,sin(v*3.82));
                rock+=_Color.rgb*heatLine*(.035*trench+.66*seam);
                rock+=_Color.rgb*(.065*trench+.77*seam+.58*(bevel-trench))*hot;
                rock+=float3(1.,.97,.84)*seam*hot*hot*.88;
                float opacity=saturate(.89*bevel+trench+.53*margin)*_Extent.y*reveal;
                return half4(rock,opacity);
            }
            ENDCG
        }
    }
}
