Shader "MemeDuel/Festival"
{
    Properties {
        _Clock("Seconds",Float)=0
        _Mark("Position, bass, finish",Vector)=(.5,.5,0,0)
        _Trim("Seat",Vector)=(.44,.9,.81,1)
    }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float _Clock;
            float4 _Mark,_Trim;
            static const float PI=3.1415926;
            static const float TAU=6.2831853;
            float rnd(float x){return frac(sin(x*12.9898+7.233)*4374.54);}
            float2 spin(float2 p,float angle){
                float s=sin(angle),c=cos(angle);
                return float2(p.x*c-p.y*s,p.y*c+p.x*s);
            }
            float edge(float x,float w){return 1.-smoothstep(w,w+.003,abs(x));}
            float peak(float x,float y,float w){return exp2(-abs(x-y)*w);}
            float hex(float2 p){
                p=abs(p);
                return max(p.y,p.x*.8660254+p.y*.5);
            }
            float skyline(float2 uv,float horizon,float blocks,float rate){
                float f=uv.x*blocks+_Clock*rate;
                float value=rnd(floor(f)+blocks);
                float roof=horizon+.057*value+.106*pow(value,6.);
                float city=step(uv.y,roof);
                float2 grid=frac(float2(f*3.,uv.y*94.));
                float panes=step(.45,rnd(floor(uv.y*94.)*8.5+floor(f*3.)));
                float light=panes*step(.29,grid.x)*step(.58,grid.y)*step(uv.y,roof-.006);
                return city*(1.+light);
            }
            half4 frag(v2f_img i):SV_Target {
                float t=_Clock;
                float2 uv=i.uv;
                float2 p=(uv-_Mark.xy)*float2(1.7777778,1.);
                float r=length(p);
                float a=atan2(p.y,p.x+.0001);
                float bass=_Mark.z, punch=_Mark.w;
                float show=smoothstep(1.9,2.57,t);
                float sun=smoothstep(2.1,2.94,t);
                float end=smoothstep(8.18,8.57,t);
                float3 marine=float3(.014,.04,.138);
                float3 teal=float3(.028,.959,.643);
                float3 cyan=float3(.226,.88,1.);
                float3 gold=float3(1.,.779,.092);
                float3 amber=float3(1.,.294,.065);
                float3 flash=float3(1.,.977,.76);
                float3 c=marine+float3(.013,.036,.123)*saturate(uv.y*1.8);
                c+=lerp(.14*_Trim.rgb,.32*teal,show)*exp2(-5.2*r*r);
                float band=rnd(floor((a/TAU+.5)*43.));
                float strand=frac(a*4.5+t*.047+r*.28);
                c+=lerp(teal,cyan,band)*(.028+.113*band)*smoothstep(.42,.49,strand)*(1.-smoothstep(.52,.62,strand));
                // Restrained halftone in the four corners.
                float2 dots=frac(spin(uv*float2(16.,9.),.34)*7.)-.5;
                c+=float3(.05,.09,.13)*(1.-smoothstep(.17,.29,length(dots)))*smoothstep(.31,.88,r);
                float reveal=peak(t,2.43,7.);
                float diskR=.286+.024*bass+.11*reveal;
                float silhouette=1.-smoothstep(diskR,diskR+.004,r);
                float3 sunColor=lerp(amber,flash,smoothstep(-.255,.299,p.y));
                float scan=1.-step(.84,frac((p.y+.012*t)*50.))*smoothstep(.00,.25,-p.y);
                c=lerp(c,sunColor,silhouette*sun*.89*scan);
                c+=gold*(.72*edge(r-diskR-.017,.003)+.4*edge(r-diskR-.029,.001))*sun;
                float2 h=spin(p,t*.096);
                float lock=hex(h);
                float symbol=hex(spin(p,-.13*t));
                c+=lerp(_Trim.rgb,teal,show)*(.45*edge(lock-.373,.003)+.81*edge(lock-.411,.001));
                c+=gold*(.46*edge(symbol-.345,.002)+.32*edge(symbol-.461,.002));
                c+=lerp(gold,flash,bass)*edge(lock-.394,.011)*step(.6,frac(a*9.55+t*.32))*.78;
                float horizon=.188+.047*sin(uv.x*16.+.21*t)+.018*sin(uv.x*26.);
                float blocks=skyline(uv,horizon+.015,67.,-.12);
                c=lerp(c,lerp(float3(.042,.11,.21),teal*.53,step(1.5,blocks)),step(.5,blocks)*sun);
                blocks=skyline(uv,horizon-.054,42.,.17);
                c=lerp(c,lerp(marine,gold*.82,step(1.5,blocks)),step(.5,blocks)*sun);
                // The stage and spotlight remain in a flat printed perspective.
                float2 floorPos=(uv-float2(_Mark.x,.112))*float2(1.78,4.52);
                float floorR=length(floorPos);
                float ellipse=1.-smoothstep(.472,.48,floorR);
                c=lerp(c,marine+float3(.043,.173,.237)*exp2(-floorR*floorR*7.),ellipse*sun);
                c+=teal*sun*(edge(floorR-.473,.007)+.43*edge(floorR-.434,.004));
                c+=gold*sun*edge(floorR-.453,.007)*step(.31,frac(floorPos.x*33.+t));
                c+=cyan*sun*.6*edge(floorR-.29-.115*(1.-bass),.006)*bass;
                // Streamers start as fine flecks and stretch into converging lines.
                float sector=(a/TAU+.5)*152.;
                float phase=rnd(floor(sector));
                float kite=abs(frac(sector)-.5);
                float streak=step(.52,phase)*(1.-smoothstep(.027,.16,kite));
                float q=frac(phase*11.-t*(.28+phase*.42)+.79*r);
                float slice=smoothstep(.84,.93,q)*(1.-smoothstep(.968,.992,q));
                c+=lerp(teal,gold,step(.76,phase))*streak*slice*(.61+.42*bass)*smoothstep(.24,.5,r);
                c+=flash*reveal*exp2(-r*2.9);
                c+=gold*peak(t,1.89,8.)*exp2(-r*8.)*.68;
                float black=smoothstep(7.13,7.82,t)*(1.-smoothstep(7.928,8.,t));
                c=lerp(c,c*.24+teal*streak*.3,black);
                float travel=saturate((t-7.986)*3.);
                float arrival=smoothstep(7.91,8.01,t)*(1.-smoothstep(8.06,8.61,t));
                float cut=abs(frac(a*2.1+r*.26+.2)-.5);
                float3 crash=lerp(marine,amber,saturate((.34+phase-.73*r)*3.));
                crash=lerp(crash,flash,saturate(1.-r*1.43+.17*band));
                crash+=step(cut,.08)*gold*.63;
                crash+=step(kite,.06)*gold*.79*step(.56,phase);
                crash+=exp2(-33.*abs(r-.34-.54*travel))*flash;
                c=lerp(c,crash,arrival);
                c=lerp(c,marine+.14*_Trim.rgb*exp2(-2.4*r)+.23*streak*gold,end*.89);
                c+=punch*.15*streak*flash;
                c*=1.-(1.-show)*.78*smoothstep(.197,.31,abs(uv.y-.5));
                c*=1.-show*.62*(1.-smoothstep(.32,.49,uv.x))*smoothstep(.50,.63,_Mark.x);
                c*=1.-.49*smoothstep(.6,1.34,length((uv-.5)*float2(1.92,1.61)));
                return half4(GammaToLinearSpace(saturate(c)),1);
            }
            ENDCG
        }
    }
}
