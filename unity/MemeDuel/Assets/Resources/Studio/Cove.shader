Shader "MemeDuel/Cove"
{
    Properties {
        _Color("Far rail",Color)=(1,.22,.5,1)
        _Near("Near rail",Color)=(.18,.97,.85,1)
        _Kind("Near lanterns",Float)=0
        _FarKind("Far lanterns",Float)=0
        _Drift("Light position",Vector)=(0,1,0,0)
    }

    SubShader
    {
        // Last opaque surface. Only exposed floor fragments need lighting.
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color,_Near;
            half _Kind,_FarKind;
            float4 _Drift;
            struct App {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct Data {
                float4 pos:SV_POSITION;
                float2 deck:TEXCOORD0;

            };
            Data vert(App v){
                Data o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.deck=(v.uv-.5)*float2(48.,28.);

                return o;
            }
            float blur(float d){return rcp(1.+d*d);}

            half4 frag(Data i):SV_Target {
                // Mitred recess follows the Blender deck one metre above the floor.
                float2 p=i.deck;
                half kind=lerp(_Kind,_FarKind,smoothstep(-.85,.85,p.y));
                half3 wash=lerp(half3(.016,.032,.188),half3(.082,.022,.042),kind);
                half3 lip=lerp(half3(.056,.219,.836),half3(.86,.27,.048),kind);
                float2 v=abs(p-float2(0.,.46));
                float d=max(max(v.x-9.75,v.y-5.52),(v.x+v.y-13.80)*.707107);
                float aa=max(fwidth(d),.012);
                // The emitters stay fixed. Only a broad pool of bounced light moves.
                float key=blur((v.x-5.-1.15*_Drift.x)*.63);
                float side=blur((p.y-3.6-.93*_Drift.y)*.7);
                float light=1.-(1.-key)*(1.-side);
                // Distance along each run follows the chamfer across the corners.
                float corner=max(0.,1.47+.585786*d);
                float u=v.x-v.y-4.23;
                float run=9.75+d+u-.292893*(corner+clamp(u,-corner,corner));
                float joint=abs(frac(run*.5)-.5);
                float seamAA=max(.008,fwidth(run)*.26);
                half3 rail=lerp(_Near.rgb,_Color.rgb,smoothstep(-.9,.9,p.y));
                half3 base=half3(.0011,.0024,.01);
                // A narrow shadow under the overhang, then the reflected team rail.
                float ao=smoothstep(.01,.38,d);
                float e=d-.54;
                float led=1.-smoothstep(.009,.009+aa,abs(e));
                float well=smoothstep(.53-aa,.65+aa,d);
                half3 c=base+wash*(.032+.057*light);
                c+=rail*(.013+.035*light)*blur((d-.33)*5.3);
                float nearBar=smoothstep(.027-seamAA,.027+seamAA,joint);
                c+=rail*(.12+.12*light)*(.41+.59*nearBar)*(led+.46*blur(e*27.)+.22*blur(e*8.));
                // Blurred echo of the deck's fourteen angled vents under the near rail.
                float x=v.x*1.057+.14*d;
                float vents=smoothstep(3.89,4.12,x)*(1.-smoothstep(5.76,6.02,x));
                float tilt=abs(frac((x-4.06)/.135)-.5);
                float grain=smoothstep(.0,.5,tilt);
                c+=rail*saturate(-p.y)*(.003+.017*grain)*vents*blur((d-.32)*6.);
                c*=.17+.83*ao;

                // Recessed glass. LED dot radius is filtered in screen space.
                float2 cell=frac(p*5.4)-.5;
                float span=max(max(fwidth(p.x),fwidth(p.y))*5.4,.04);
                float dotLight=1.-smoothstep(.139-.28*span,.139+.8*span,length(cell));
                half3 panel=base+wash*(.06+.125*light+.044*blur(d-1.5));
                panel+=lip*dotLight*(.019+.052*light);
                panel+=rail*blur(e*5.)*(.017+.061*light);
                // Brushed outer ring and light caught on the bevel.
                float lipLine=1.-smoothstep(.01,.01+aa,abs(d-.687));
                panel+=lip*(.064+.088*light)*(lipLine+.5*blur((d-.715)*13.));

                // An inset lighting bank at the back of the stage with a soft reflection
                // on the glass shelf. Joints and light strips do not move.
                float bar=abs(frac(run*.46)-.5);
                float seam=smoothstep(.014-seamAA,.014+seamAA,bar);
                float hot=smoothstep(.12,.18,bar);
                float upper=d-1.66;
                float inset=smoothstep(.03,.05,upper);
                float top=smoothstep(.19,.21,upper);
                float strip=1.-smoothstep(.02-aa*.45,.03+aa*.8,abs(upper-.13));
                float wide=blur((upper+.115)*5.1);
                half3 metal=base+wash*(.04+.10*light);
                metal+=lip*(.08+.09*light)*blur(upper*39.);
                metal*=1.-.77*inset;
                metal+=lip*(.081+.178*light)*hot*(strip+.34*blur((upper-.13)*11.));
                metal+=lip*(.014+.025*light)*top;
                metal*=.53+.47*seam;
                panel+=lip*(.016+.071*light)*wide*(.18+.82*hot);
                panel=lerp(panel,metal,smoothstep(-.09,-.04,upper));
                return half4(lerp(c,panel,well),1.);
            }
            ENDCG
        }
    }
}
