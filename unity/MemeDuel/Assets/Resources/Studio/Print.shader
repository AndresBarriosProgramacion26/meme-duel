Shader "MemeDuel/Print"
{
    Properties {
        _MainTex("Surface",2D)="white"{}
        _Color("Colour",Color)=(1,1,1,1)
        _Mode("0=face,1=arena,2=screen,3=transparent trim",Float)=0
        _Finish("0=plain,1=silver,2=prism",Float)=0
        _Half("Near or far",Float)=0
        _Joint("Between different fields",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+1" "RenderType"="Opaque" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Color;
            float _Mode,_Finish,_Half,_Joint;
            struct App {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct Data {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            Data vert(App v){
                Data o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
                if(abs(_Half)>.5)o.uv.y=o.uv.y*.5+(_Half>0?.5:0.);
                return o;
            }
            // Distances in card widths. The illustration and type stay inside the rails.
            // Mode 3 bakes the same two edges once for the hand and the 2D close-up.
            half4 FinishTrim(float2 uv,float d,float grade){
                float aa=clamp(fwidth(d)*.58,.00085,.004);
                if(d<-.004 || d>.037 || grade<.5)return half4(0,0,0,0);
                float coverage=smoothstep(.004-aa,.004+aa,d)*(1.-smoothstep(.030-aa,.030+aa,d));
                float2 local=min(uv,1.-uv)*float2(1.,1.61);
                float axis=max(local.x,local.y);
                float stepSize=abs(frac(axis*14.+.25)-.5);
                float glint=1.-smoothstep(.035,.12,abs(stepSize+abs(d-.017)*17.-.24));
                float inner=smoothstep(.009-aa,.009+aa,d)*(1.-smoothstep(.025-aa,.025+aa,d));
                float corner=1.-smoothstep(.105,.19,axis);
                float light=.52+.48*cos((uv.x+uv.y*1.61)*10.4);
                half3 metal=lerp(half3(.55,.73,.92),half3(.97,.998,1.),light);
                half3 enamel=lerp(half3(.15,.28,.51),half3(.47,.82,.97),light);
                if(grade>1.5){
                    float phase=6.283*(uv.x*.77-uv.y*1.3)+.6*light;
                    half3 colour=.64+.35*cos(phase+float3(0.,2.094,4.189));
                    metal=lerp(half3(1.,.68,.26),half3(1.,.99,.8),light);
                    enamel=colour*(.82+.18*stepSize);
                    // Two gold fillets around a channel of coloured glass.
                    float bevel=1.-smoothstep(.0013,.0013+aa,abs(abs(d-.017)-.006));
                    enamel=lerp(enamel,half3(.24,.11,.22),bevel*.82);
                }
                half3 ink=lerp(metal,enamel,inner);
                ink=lerp(ink,half3(1.,1.,.98),glint*(.27+.68*corner));
                #ifndef UNITY_COLORSPACE_GAMMA
                ink=GammaToLinearSpace(ink);
                #endif
                return half4(ink,coverage*.97);
            }
            half4 frag(Data i):SV_Target {
                float2 p=abs(i.uv-.5)*2.;
                half3 c=tex2D(_MainTex,i.uv).rgb*_Color.rgb;
                if(_Mode<.5 || _Mode>2.5){
                    float2 q=max(p-float2(.897,.936),0.)*float2(1.,1.61);
                    float d=(.103-length(q))*.5;
                    if(_Mode>2.5)return FinishTrim(i.uv,d,_Finish);
                    clip(d);
                    if(_Finish>.5){
                        half4 ink=FinishTrim(i.uv,d,_Finish);
                        c=lerp(c,ink.rgb,ink.a);
                    }
                }else if(_Mode<1.5){
                    // Half extents in metres. Hide the print edge inside the corner casting.
                    clip(12.70-dot(p,float2(8.945,4.925)));
                    c*=.84+.16*saturate(1.-dot(p,p));
                    // The join is flush, with a narrow enamel edge and inset LEDs.
                    float gap=p.y*4.925;
                    float aa=max(.004,fwidth(gap));
                    float edge=1.-smoothstep(.031,.031+aa,gap);
                    float wire=1.-smoothstep(.005,.005+aa,abs(gap-.024));
                    float dash=1.-smoothstep(.14,.20,abs(frac(i.uv.x*48.)-.5));
                    half3 hue=lerp(half3(.055,.52,.61),half3(.74,.085,.26),step(0.,_Half));
                    half3 lip=half3(.003,.009,.024)+hue*wire*(.21+.74*dash);
                    c=lerp(c,lip,edge*_Joint);
                }
                return half4(c,1);
            }
            ENDCG
        }
    }
}