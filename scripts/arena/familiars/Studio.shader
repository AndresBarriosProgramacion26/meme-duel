Shader "MemeDuel/PreviewStudio" {
    Properties { _Mode("Mode",Float)=0 _Accent("Accent",Color)=(1,1,1,1) _Clock("Time",Float)=0 }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float3 local:TEXCOORD1; };
            float _Mode;
            float4 _Accent;
            float _Clock;
            v2f vert(appdata v) {
                v2f i;
                i.position=UnityObjectToClipPos(v.vertex);
                i.uv=v.uv;
                i.local=v.vertex.xyz;
                return i;
            }
            float hash(float2 p) { return frac(sin(dot(p,float2(191.36,11.894)))*4473.345); }
            float streep(float x,float t) { return 1-smoothstep(t*.84,t*1.16,abs(x)); }
            float3 theme(float x) {
                return x<1?float3(.26,1,.79):x<2?float3(1,.275,.61):x<3?float3(1,.64,.17):float3(.24,.72,1);
            }
            float3 backdrop(float2 uv) {
                float x=uv.x*4,y=uv.y;
                float2 q=float2(frac(x)-.5,(y-.54)*1.53);
                float3 c=theme(x);
                float3 rgb=float3(.029,.034,.106)+float3(.047,.078,.125)*(.74+.26*sin(y*5.8));
                float fade=1-smoothstep(.25,.52,abs(q.x));
                rgb+=.157*c*fade*exp(-dot(q,q)*4.7);
                float2 dots=uv*float2(173,69);
                float dotMask=1-smoothstep(.13,.213,length(frac(dots)-.5));
                rgb+=c*.093*dotMask*fade*smoothstep(.30,.71,y)*(1-smoothstep(.73,.879,y));
                float ring=length(q);
                rgb+=c*fade*.14*streep(ring-.369,.0014);
                float phi=atan2(q.y,q.x);
                float key=smoothstep(.73,.79,sin(phi*14+_Clock*.63));
                rgb+=c*fade*key*.255*streep(ring-.386,.0031);
                float2 sp=uv*float2(46,19)+float2(0,-_Clock*.072);
                float2 pos=frac(sp)-.5;
                float fg=hash(floor(sp));
                float pulse=.615+.385*sin(fg*51+_Clock*2.88);
                float star=abs(pos.x)+abs(pos.y);
                rgb+=c*fade*step(.91,fg)*(1-smoothstep(.023,.105,star))*pulse*smoothstep(.25,.64,y)*(1-smoothstep(.75,.86,y));
                float horizon=.337;
                float h=horizon-y;
                float2 grid=float2((uv.x-.5)*7.5,2.2)/(.8+max(h,0)*5);
                float2 dist=abs(frac(grid)-.5);
                rgb+=float3(.105,.11,.22)*(.62+.38*fade)*smoothstep(0,.14,h)*smoothstep(.02,.13,y)*streep(min(dist.x,dist.y),.006);
                rgb+=.067*c*exp(-abs(y-.26)*19)*fade;
                rgb*=.72+.28*smoothstep(.02,.26,y);
                rgb+=.088*streep(y-.86,.001)*step(.038,uv.x)*step(uv.x,.962);
                rgb+=float3(.26,1,.79)*streep(y-.86,.002)*step(.038,uv.x)*step(uv.x,.180);
                return rgb;
            }
            fixed4 frag(v2f i):SV_Target {
                float3 c=LinearToGammaSpace(_Accent.rgb);
                float3 rgb;
                if (_Mode<.5) rgb=backdrop(i.uv);
                else {
                    float2 p=i.local.xz*2;
                    float r=length(p);
                    float a=atan2(p.y,p.x);
                    float mark=smoothstep(-.1,.1,sin(6*a+_Clock*.91));
                    rgb=float3(.099,.121,.235)+.052*c;
                    if(i.local.y>.99){
                        rgb+=c*(.156*r*r+.11*saturate(-p.y));
                        rgb*=.52+.48*smoothstep(.28,.68,r);
                        rgb+=c*streep(r-.818,.005)*.4;
                        rgb+=c*streep(r-.883,.011)*mark*.62;
                        rgb+=c*streep(r-.979,.021)*.93;
                    } else {
                        rgb+=c*.84*streep(i.local.y-.52,.178);
                        rgb+=c*streep(i.local.y+.34,.12)*.44;
                        rgb*=.72+.28*smoothstep(-.99,.19,i.local.y);
                    }
                }
                return float4(GammaToLinearSpace(saturate(rgb)),1);
            }
            ENDCG
        }
    }
}