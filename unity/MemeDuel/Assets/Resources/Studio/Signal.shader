Shader "MemeDuel/Signal"
{
    Properties {
        _Clock("Seconds",Float)=0
        _Mode("Sequence",Float)=0
        _Ink("Key",Vector)=(1,.38,.52,1)
        _Accent("Pair",Vector)=(.2,.42,1,1)
        _Center("Centre",Vector)=(.5,.5,0,0)
        _Pulse("Landing",Float)=0
        _Weight("Strength",Float)=1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            // All distances, trails and paths below are in a flat, screen-aligned canvas.
            // One unit is 450 vertical points on the 1600 x 900 canvas.
            float4 _Ink,_Accent,_Center;
            float _Clock,_Mode,_Pulse,_Weight;
            static const float TAU=6.2831853072;
            float2 spin(float2 p,float a){
                float c=cos(a),s=sin(a);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            float rnd(float n){ n=frac(n*.1031);n*=n+33.33;n*=n+n;return frac(n); }
            float hash2(float2 p) {
                float3 b=frac(p.xyx*float3(.1031,.1030,.0973));
                b+=dot(b,b.yzx+33.33);
                return frac((b.x+b.y)*b.z);
            }
            float curve(float d,float w){
                return 1.-smoothstep(max(0.,w-.002),w+.002,abs(d));
            }
            float filament(float d,float k){
                d=abs(d);
                return .74*curve(d,k)+.82*exp2(-d*68.)+.27*exp2(-d*17.);
            }
            float nPoly(float radius,float angle,float n){
                float side=TAU/n;
                return radius*cos(side*(frac(angle/side+.5)-.5));
            }
            float crossStar(float2 p){
                float d=dot(p,p);
                float ray=min(abs(p.x),abs(p.y))*21.;
                return exp2(-d*125.)+1.8*exp2(-d*1200.)+.95*exp2(-d*8.-ray*6.);
            }
            float3 air(float2 p,float t,float3 ink,float3 accent) {
                float2 spark=spin(p,.19);
                float3 col=0.;
                [unroll] for(int k=0;k<2;k++){
                    float layer=7.+k*6.;
                    float2 uv=spark*layer+float2(k*3.81,-t*(1.1+k*1.5));
                    float2 cell=floor(uv);
                    float seed=hash2(cell);
                    float2 d=frac(uv)-.5+(float2(seed,rnd(seed*93.))-.5)*.64;
                    float pulse=.62+.37*sin(8.*t+79.*seed);
                    float glitter=crossStar(d/(.1+.5*seed));
                    col+=lerp(accent,ink,seed)*step(.63,seed)*glitter*pulse*(k==0?.8:.47);
                }
                return col;
            }
            float4 contactWave(float2 p){
                float t=saturate(_Clock/.57);
                float u=1.-pow(1.-t,3.);
                // _Center.zw is the projected half-size of this particular face.
                // Carve out its rounded rectangle even for a rotated defender.
                float2 edge=abs(p)-max(float2(.03,.03),_Center.zw-.014);
                float sd=length(max(edge,0.))+min(max(edge.x,edge.y),0.)-.014;
                float outside=smoothstep(-.005,.009,sd);
                float rim=exp2(-36.*abs(sd-.009))*(1.-smoothstep(.02,.61,t));
                p.y*=1.23;
                float r=length(p);
                float a=atan2(p.y,p.x+.00001);
                float spread=(.115+u*(.54+.46*_Weight));
                float scallop=.004*sin(a*15.+t*7.)+.006*sin(a*7.);
                float wave=filament(r-spread-scallop,.009*(1.-u));
                float second=filament((r-spread*.77)*1.3,.003)*(.42+.36*cos(a*12.+t*11.));
                float ring=exp2(-22.*abs(r-spread+.02))*.36;
                float glint=rnd(floor((a/TAU+.5)*84.));
                float streak=step(.72,glint)*exp2(-23.*abs(r-spread*(.9+.27*glint)));
                float light=saturate(wave*.56+second*.66+ring+rim*.92+streak*.7);
                float3 hue=lerp(_Ink.rgb,float3(1,1,.98),saturate(wave*.47+second*.6+rim*.85));
                float alpha=outside*light*(1.-t)*(.29+.54*_Weight);
                return float4(GammaToLinearSpace(saturate(hue)),alpha);
            }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 p=(i.uv-_Center.xy)*float2(3.55555556,2.);
                if(_Pulse>.5)return contactWave(p);
                float3 ink=_Ink.rgb,accent=_Accent.rgb;
                float t=_Clock,r=length(p);
                float a=atan2(p.y,p.x+.00001);
                float merge=smoothstep(.64,1.17,t);
                float reveal=smoothstep(1.14,1.52,t);
                float flash=exp2(-abs(t-1.214)*14.);
                float surge=smoothstep(.15,1.16,t);
                float inv=1.-reveal;
                float fold=1.-.71*merge+.69*reveal;
                float ring=0.;
                float3 white=float3(1.,.99,.92);
                float3 c=float3(.025,.027,.103)+ink*.04+accent*.03;
                float k=saturate(.66+.22*sin(2.*a+1.8*t)+.18*cos(6.*a-t));
                c+=lerp(ink,accent,k)*(.06+exp2(-r*r*1.62)*.38);
                // Champagne sparks, narrow radial strokes, and a printed dot field in the corners.
                float2 d=frac(spin(p,.34)*54.)-.5;
                float dots=1.-smoothstep(.13,.2,length(d));
                c+=dots*lerp(ink,accent,k)*.08*smoothstep(.67,1.87,r);
                float sector=(a/TAU+.5)*412.;
                float beam=rnd(floor(sector)+51.);
                float span=frac(r*.48+beam+t*(.72+.74*beam));
                float streak=smoothstep(.76,.995,span)*smoothstep(.51,.92,r)*step(.68,beam)*(.18+.46*reveal);
                c+=lerp(ink,white,.53)*streak*pow(saturate(1.-abs(frac(sector)-.5)*2.),2.);
                float2 N=p/(fold+.0001);
                float R=r/fold;
                if(_Mode<.5){
                    // Two interleaved currents. Each one keeps its own leading and trailing colour.
                    float dial=a+2.93*log(1.+R*2.)+3.05*t+merge*.91;
                    float f=frac(dial/TAU);
                    float3 ribbon=f<.5?accent:ink;
                    float q=frac(2.*f);
                    float edge=pow(saturate(1.-abs(q-.46)*2.2),4.);
                    float3 strands=ribbon*(.45*edge+.16*(.5+.5*cos(q*48.+R*3.)));
                    strands+=lerp(ribbon,white,.42)*filament((q-.37)*(.27+.53*r),.005)*.75;
                    strands+=ribbon*filament((q-.58)*(.27+.58*r),.008)*.54;
                    c+=strands*(.2+.8*inv)*smoothstep(.03,.24,r)*(1.-smoothstep(1.08,2.26,R));
                    c+=lerp(ink,accent,.5)*exp2(-abs(R-.6)*4.2)*.2;
                }else if(_Mode<1.5){
                    // Rippling tuning lanes, divided like a musical bar.
                    float2 x=spin(N,.13);
                    float lineT=frac((x.y+t*.49)*1.65);
                    float bars=abs(frac(x.x*15.5)-.5);
                    float mu=length(float2(x.x,(lineT-.46)*3.71));
                    float gate=1.-smoothstep(.91,1.17,abs(x.x));
                    float lane=filament(mu-.94,.008)*gate;
                    lane+=filament(mu-.886,.004)*gate*.33;
                    lane+=curve(mu-.81,.013)*step(.28,bars);
                    float rim=1.-smoothstep(.68,1.27,length(N));
                    c+=lerp(ink,white,.44)*lane*(.35+.61*inv)*(.34+.66*rim);
                    float trace=smoothstep(.925,1.,frac(x.x*22.))*(.46+.47*sin(t*7.+x.x*48.));
                    c+=ink*trace*(.1+.21*inv);
                }else if(_Mode<2.5){
                    // Gold satellite tracks pass through an indigo night sky.
                    c*=.61;
                    [unroll] for(int j=0;j<3;j++){
                        float2 Q=spin(N,.4+j*1.13-.3*t);
                        float e=length(Q*float2(.86,2.63))-.96;
                        float s=atan2(Q.y*2.63,Q.x*.86+.00001);
                        float part=frac(s/TAU+.6*t+j*.47);
                        float trail=pow(part,3.)*(1.-smoothstep(.966,1.,part));
                        c+=lerp(ink,j==1?accent:white,.37)*(filament(e,.006)*(.105+.92*trail)+.19*curve(e-.044,.005));
                        c+=lerp(ink,white,.28)*filament(e-.031,.001)*.11;
                    }
                    c-=exp2(-r*r*8.)*.07;
                }else if(_Mode<3.5){
                    // Two concentric medallions, rising votive strokes, a moonlit crest.
                    float node=nPoly(R,a+1.1*t,4.);
                    float star=min(abs(node-.578),abs(nPoly(R,a+.785398+1.1*t,4.)-.578));
                    float notch=smoothstep(.64,.69,cos(a*36.+t*2.5));
                    float seal=curve(star,.005)+.76*curve(R-.835,.006)+.45*filament(R-.9,.005);
                    seal+=.39*curve(R-.969,.026)*notch+.27*filament(R-.49,.004);
                    c+=lerp(ink,white,.36)*seal*.65;
                    float2 veil=p;
                    veil.x+=.023*sin(veil.y*3.+t);
                    float beamT=abs(frac(veil.x*5.5)-.5);
                    float h=rnd(floor(veil.x*5.5));
                    float up=smoothstep(.28,.69,frac(t*.75+h+.21*veil.y))*(1.-smoothstep(.76,1.,frac(t*.75+h+.21*veil.y)));
                    c+=accent*exp2(-beamT*13.)*up*(.21+.54*inv);
                }else if(_Mode<4.5){
                    float aperture=nPoly(R,a+.392699,8.);
                    float border=curve(aperture-.78,.01)+.59*filament(aperture-.81,.004);
                    border+=curve(aperture-.69,.031)*(.12+.28*step(.25,frac(a*12.7324)));
                    c+=lerp(ink,white,.52)*border*.75;
                    float2 v=abs(N);
                    float id=floor(v.y*17.);
                    float route=v.y+.1*saturate(2.-v.x+floor(v.y*5.)*.55);
                    float nodes=abs(frac(route*17.)-.5);
                    float streak2=frac((v.x+v.y)*.5+1.18*t+rnd(id));
                    c+=accent*(.16+pow(streak2,4.)*.85)*exp2(-nodes*21.)*smoothstep(.52,.83,aperture);
                    float2 cell=frac(v*16.)-.5;
                    float bit=step(.82,hash2(floor(v*16.)+3.));
                    c+=ink*(1.-smoothstep(.18,.21,max(abs(cell.x),abs(cell.y))))*bit*.29;
                }else if(_Mode<5.5){
                    float3 key=lerp(ink,accent,smoothstep(-.35,.35,p.x));
                    c+=key*exp2(-abs(abs(p.x)-1.07)*5.)*.39;
                    float2 o=p-float2(0,1.35);
                    float l=length(o);
                    float s=atan2(o.x,-o.y+.00001);
                    float b=smoothstep(.48,1.,cos(s*73.));
                    float arc=filament(l-1.56,.011)+filament(l-1.72,.005)*.5+curve(l-1.81,.025)*b;
                    c+=key*arc*(.35+.57*inv);
                    c+=key*exp2(-abs(s-.76*sin(t*5.-1.72))*9.)*.36;
                }else{
                    c+=ink*filament(nPoly(R,a-.33*t,6.)-.69,.006)*.55;
                    c+=accent*curve(nPoly(R,a+.33*t,6.)-.86,.018)*.63;
                }
                // A new burst follows the actual reveal and then recedes behind the print.
                float t2=saturate((t-1.14)/.8);
                float wave=.21+1.68*(1.-(1.-t2)*(1.-t2));
                c+=ink*filament(r-wave,.012)*(1.-t2)*reveal*.74;
                c+=lerp(ink,white,.24)*exp2(-abs(r-.633)*6.)*reveal*.22;
                c+=ink*reveal*.2*exp2(-abs(p.y)*13.);
                c+=lerp(ink,white,.53)*flash*exp2(-r*r*1.7)*.92;
                c+=air(p,t,ink,accent);
                c*=1.-.61*smoothstep(.92,2.16,r);
                c+=white*.012*(hash2(floor(i.uv*float2(1600.,900.)))-.5);
                return float4(GammaToLinearSpace(saturate(c)),1.);
            }
            ENDCG
        }
    }
}
