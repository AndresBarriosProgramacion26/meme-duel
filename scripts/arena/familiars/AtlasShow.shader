Shader "MemeDuel/StudioAtlas"
{
    Properties
    {
        _Mode("Surface",Float)=0
        _Clock("Clock",Float)=0
        _Arrival("Arrival",Range(0,1))=0
        _Pulse("Pulse",Range(0,1))=0
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 local:TEXCOORD1;float4 screen:TEXCOORD2; };
            float _Mode,_Clock,_Pulse,_Arrival;
            v2f vert(appdata v) {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.local=v.vertex.xyz;
                o.screen=ComputeScreenPos(o.pos);
                return o;
            }
            float hash(float2 p){return frac(sin(dot(p,float2(17.21,375.22)))*5371.4);}
            float lane(float value,float width) {
                float aa=max(.00021,fwidth(value)*.45);
                return 1-smoothstep(width-aa,width+aa,abs(value));
            }
            float halo(float r,float center,float width,float spread) {
                return .72*lane(r-center,width)+.44*exp(-abs(r-center)/spread);
            }
            float3 sky(float2 uv) {
                float aspect=_ScreenParams.x/_ScreenParams.y;
                float2 p=(uv-float2(.515,.520))*float2(aspect,1);
                float r=length(p);
                float a=atan2(p.y,p.x);
                float edge=saturate(1-r*.86);
                float3 mint=float3(.22,1,.806);
                float3 pink=float3(1,.148,.52);
                float3 blue=float3(.18,.33,1);
                float3 color=lerp(float3(.025,.021,.091),float3(.082,.107,.249),smoothstep(.1,.79,edge));
                color+=lerp(blue,mint,.21)*.23*exp(-r*r*3.46);
                color+=pink*.156*exp(-length(p-float2(.56,.012))*4.);
                color+=mint*.146*exp(-length(p+float2(.565,.016))*4.);
                float x=p.x-p.y*.47;
                float band=sin(x*22+3.63);
                float ribs=1-smoothstep(.001,.041,abs(cos(40*x+.63)));
                color+=blue*(.018+.061*smoothstep(.41,.5,band)+.063*ribs)*smoothstep(.46,.76,r);
                float2 dots=frac((p+8)*76)-.5;
                float gloss=smoothstep(.11,.35,uv.y)*(1-smoothstep(.58,.95,uv.y));
                color+=lerp(mint,pink,smoothstep(-.48,.38,p.x))*.13*(1-smoothstep(.069,.177,length(dots)))*gloss;
                float3 iris=lerp(mint,pink,smoothstep(-.63,.59,p.x));
                float theta=a-.14*_Clock;
                float slices=smoothstep(.13,.15,cos(theta*7));
                float brackets=smoothstep(.37,.45,sin(91*theta));
                float thick=halo(r,.386,.001,.008)*.29;
                thick+=halo(r,.415,.002,.008)*.35*slices;
                thick+=lane(r-.404,.0052)*brackets*.22;
                thick+=lane(r-.278,.0012)*.28;
                thick+=lane(r-.322,.006)*.21*step(.97,sin(a*33+_Clock*.63));
                thick+=halo(r,.476,.0006,.006)*.154*step(.6,cos(a*12+.45*_Clock));
                float3 trace=lerp(blue,iris,.86);
                color+=thick*trace*(.83+.48*_Arrival);
                color+=trace*exp(-abs(r-.337)*15)*.078;
                float2 spark=(p+float2(.043,-_Clock*.031))*17;
                float2 sp=frac(spark)-.5;
                float random=hash(floor(spark));
                float light=step(.931,random)*(.65+.35*sin(_Clock*2.77+random*37));
                color+=light*iris*(1-smoothstep(.012,.073,abs(sp.x)+abs(sp.y)));
                float pulse=(_Pulse+.15)*exp(-abs(r-.391)*12);
                color+=iris*.17*pulse;
                float hue=.23+sin(a*27.42+.4)*.183;
                color+=iris*.424*pulse*lane(frac(a*23.255)-hue,.057);
                color*=smoothstep(-.1,.29,uv.y)*.58+.42;
                return color;
            }
            float3 dais(float3 p) {
                float2 pos=p.xz*2;
                float r=length(pos),a=atan2(pos.y,pos.x);
                float3 m=float3(.234,1,.79),b=float3(.231,.327,1),h=float3(1,.201,.509);
                float3 c=lerp(m,h,.5+.5*sin(a*2+.3));
                float3 rgb=float3(.054,.063,.157);
                if(p.y<.99) {
                    rgb+=.61*c*lane(p.y-.31,.142);
                    rgb+=.22*b*lane(p.y+.41,.074);
                    rgb+=.138*c*exp(-abs(p.y-.31)*3);
                    rgb*=.81+.19*cos(a*15);
                    return rgb;
                }
                float x=smoothstep(-.28,0,sin(6*a+_Clock*.39));
                float marks=smoothstep(.35,.68,sin(a*123+_Clock*.78));
                float2 grid=abs(frac(pos*7.)-.5);
                rgb+=b*lane(min(grid.x,grid.y),.012)*.088;
                rgb+=lerp(b,c,.4)*(.117+.287*r*r);
                rgb+=c*halo(r,.971,.007,.019)*.88;
                rgb+=m*lane(r-.892,.014)*x*.94;
                rgb+=c*lane(r-.921,.011)*marks*.57;
                rgb+=b*halo(r,.714,.002,.009)*.50;
                rgb+=m*halo(r,.67,.005,.028)*.47;
                rgb+=m*halo(r,.407,.003,.021)*.54;
                rgb+=c*_Pulse*halo(r,.62+.18*(1-_Pulse),.023,.087)*.69;
                rgb*=.27+.73*smoothstep(.064,.47,r);
                return rgb;
            }
            float4 frag(v2f i):SV_Target {
                float3 rgb=_Mode<.5?sky(i.uv):dais(i.local);
                float2 uv=i.screen.xy/i.screen.w;
                float shade=(1-smoothstep(.125,.286,uv.y))*(1-smoothstep(.282,.506,uv.x));
                rgb=lerp(rgb,float3(.026,.028,.105),shade*.812);
                return float4(GammaToLinearSpace(saturate(rgb)),1);
            }
            ENDCG
        }
    }
}