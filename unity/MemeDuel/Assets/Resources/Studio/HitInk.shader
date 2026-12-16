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
                    float release=smoothstep(-.024,.043,t)*(1.-smoothstep(49.,171.,length(p)));
                    float ray=saturate(.81*streak+core+.45*sparks)*trail*(1.-.87*release);
                    float3 team=lerp(_Ink.rgb,gold,taper*.57);
                    float3 glow=lerp(team,fire,saturate(.76*core+.42*streak));
                    c=lerp(c,glow,ray/(a+ray-a*ray+.0001));
                    a+=ray*(1.-a);
                    // A split compression wave with its axis on the flight
                    // path. Open the centre before the companion recoils.
                    if(t>=0.&&t<.425){
                        float f=saturate((t+.008)/.39);
                        float k=1.-(1.-f)*(1.-f)*(1.-f);
                        float speed=1.-smoothstep(.032,.39,t);
                        float2 axis=float2(dot(p,dir),y);
                        float2 q=(axis-float2(8.+k*35.,0))*float2(1.16,.87);
                        float r=length(q);
                        float angle=atan2(q.y,q.x+.0001);
                        float sizeAt=(64.+k*(245.+227.*power));
                        float rimAt=sizeAt*(1.+.015*sin(5.*angle+1.7)+.009*sin(8.*angle));
                        float phase=angle*2.+.7-2.4*k;
                        float lobe=.57*sin(phase)+.26*sin(phase*2.+.85)+.17*sin(angle*7.);
                        float arc=smoothstep(-.48,.01,lobe);
                        float band=(4.+7.*power)*(1.-.76*k);
                        float gap=abs(r-rimAt);
                        float wave=(1.-smoothstep(band*.28,band+.9,gap))*arc;
                        float soft=exp2(-gap*(.064+.08*k))*(.19+.49*arc);
                        float echo=abs(r-rimAt*(.77-.04*sin(angle*3.+k*7.)));
                        float inside=(1.-smoothstep(1.,4.5,echo))*(1.-arc)*.8;
                        // Sparse tapered shards between the two arcs. No full
                        // circle of identical spokes, even at the first tick.
                        float id=(angle*.159154943+.5)*23.;
                        float seed=rnd(floor(id)+17.);
                        float along=r/rimAt;
                        float tail=.62-.36*seed;
                        float reach=.94+.52*seed+.17*_Damage.w;
                        float u=saturate((along-tail)/(reach-tail));
                        float tip=abs(frac(id)-.55+(.5-seed)*.41+.11*u);
                        float shard=(1.-smoothstep(.01,.035+.19*(1.-u),tip))
                            *smoothstep(tail,tail+.16,along)*(1.-smoothstep(reach-.11,reach,along))
                            *smoothstep(.32,.58,seed);
                        float slash=abs(axis.y-.14*axis.x)+.125*abs(axis.x-11.);
                        float flank=abs(axis.x+.26*axis.y)+.041*abs(axis.y);
                        float cutIn=(1.-smoothstep(6.,20.,min(slash,flank)))*(1.-smoothstep(.004,.058,t));
                        float coreHit=exp2(-dot(p,p)/1740.)*(1.-smoothstep(.00,.054,t));
                        float reveal=smoothstep(40.,108.,length(p+float2(0.,19.)));
                        float flare=(wave+inside+shard+.72*soft)*lerp(reveal,1.,.13);
                        float b=saturate(flare*speed+coreHit*.91+cutIn*.78);
                        float3 plume=lerp(hot,gold,saturate(.34+arc*.61+.21*seed));
                        plume=lerp(plume,fire,saturate(.71*wave+.49*inside+.78*shard+coreHit+cutIn));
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
