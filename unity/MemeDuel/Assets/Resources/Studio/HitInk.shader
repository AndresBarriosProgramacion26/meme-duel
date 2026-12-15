Shader "MemeDuel/HitInk"
{
    Properties {
        _Start("Attacker and travel",Vector)=(0,0,1,1)
        _End("Point, seconds, force",Vector)=(.5,.5,0,1)
        _Damage("Near, far, direct, finish",Vector)=(1,0,1,0)
        _Ink("Team",Vector)=(1,.09,.36,1)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float4 _Start,_End,_Damage,_Ink;
            float rnd(float x){return frac(sin(x*8.371+19.42)*3682.2451);}
            float4 frag(v2f_img i):SV_Target
            {
                float2 size=float2(1600.,900.);
                float2 canvas=float2(i.uv.x,1.-i.uv.y);
                float2 v=canvas*size;
                float2 rim=abs(canvas*2.-1.);
                float2 p=v-_End.xy;
                float t=_End.z;
                float power=_End.w;
                float3 hot=float3(1,.075,.13);
                float3 gold=float3(1,.53,.10);
                float3 fire=float3(1,.96,.81);

                // A directional warning. A local loss reaches both edges of the
                // screen. An opponent loss stays close to their companion.
                float border=1.-min(1.-rim.x,1.-rim.y);
                float burnt=smoothstep(.59,1.,border);
                float radial=smoothstep(.75,1.37,length(rim));
                float pressure=pow(border,12.);
                float grain=.96+.04*sin((canvas.y+.03*sin(canvas.x*29.))*402.);
                float veil=saturate((.25*burnt+.39*radial+.52*pressure)*grain);
                float nearHit=_Damage.x;
                float farHit=_Damage.y*pow(1.-canvas.y,2.)*smoothstep(.35,.95,canvas.x);
                float a=veil*max(nearHit,farHit);
                float3 c=lerp(float3(.69,.002,.048),hot,pressure);
                if(_Damage.z>.5){
                    float2 d=_End.xy-_Start.xy;
                    float len=max(1.,length(d));
                    float2 dir=d/len;
                    float x=dot(v-_Start.xy,dir)/len;
                    float y=dot(v-_Start.xy,float2(-dir.y,dir.x));
                    float fly=_Start.z;
                    float front=max(0.,fly+.06);
                    float taper=saturate(x/front);
                    float cut=smoothstep(0.,.16,x)*(1.-smoothstep(front-.11,front,x));
                    float trail=_Start.w*cut;
                    float width=7.+taper*42.*power;
                    float edge=abs(y)/width;
                    float streak=exp2(-edge*edge*1.35);
                    float core=1.-smoothstep(.12,.47,edge);
                    float sparks=step(.69,rnd(floor(y*.35)+23.))*(1.-smoothstep(1.,2.8,edge));
                    // Release the silhouette as the target starts to recoil.
                    float release=smoothstep(.012,.084,t)*(1.-smoothstep(55.,168.,length(p)));
                    float ray=saturate(.81*streak+core+.45*sparks)*trail*(1.-.87*release);
                    float3 team=lerp(_Ink.rgb,gold,taper*.57);
                    float3 glow=lerp(team,fire,saturate(.76*core+.42*streak));
                    c=lerp(c,glow,ray/(a+ray-a*ray+.0001));
                    a+=ray*(1.-a);
                    if(t>=0.){
                        float r=length(p);
                        float angle=atan2(p.y,p.x+.0001);
                        float id=(angle*.159154943+.5)*117.;
                        float seed=rnd(floor(id));
                        float k=1.-pow(1.-saturate((t+.018)/.39),3.);
                        float radius=(73.+k*(356.+249.*power))*(1.+.021*sin(9.*angle));
                        float outwards=1.-smoothstep(.01,.41,t);
                        float shards=saturate(1.-abs(frac(id)-.5)*3.);
                        float ring=abs(r-radius*(.76+.026*sin(angle*29.)));
                        float ring2=abs(r-.5*radius);
                        float flash=exp2(-r*r/(116.*116.))*(1.-smoothstep(.009,.086,t));
                        float spoke=step(.63,seed)*pow(saturate(1.-abs(frac(id)-.5)*3.),1.43);
                        float punch=spoke*(1.-smoothstep(.020,.097,t))*(1.-smoothstep(74.,152.+seed*195.,r));
                        float lick=pow(saturate(1.-abs(r/radius-(seed+.57)*.47)*2.83),2.);
                        float lines=shards*lick*step(.59,seed);
                        float wave=exp2(-ring*.27)+exp2(-ring*.05)*.54+exp2(-ring2*.08)*.49;
                        float b=saturate((wave+lines*2.)*outwards+flash*1.29+punch)*(1.-.76*release);
                        float3 plume=lerp(lerp(hot,gold,seed),fire,saturate(flash*1.7+wave*.62+lines*.71));
                        c=lerp(c,plume,b/(a+b-a*b+.0001));
                        a+=b*(1.-a);
                    }
                }
                return float4(GammaToLinearSpace(saturate(c)),saturate(a));
            }
            ENDCG
        }
    }
}
