Shader "MemeDuel/Print"
{
    Properties {
        _MainTex("Surface",2D)="white"{}
        _Color("Colour",Color)=(1,1,1,1)
        _Mode("0=face,1=arena,2=screen,3=trim,4=foil",Float)=0
        _Finish("0=plain,1=silver,2=prism",Float)=0
        _Subject("Subject coverage",2D)="black"{}
        _HasSubject("Use coverage",Float)=0
        _Relief("Raised varnish",Range(0,1))=1
        _FoilTier("Surface finish",Float)=0
        _FoilView("Optics",Vector)=(0,0,0,0)
        _Half("Near or far",Float)=0
        _Joint("Between different fields",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+1" "RenderType"="Opaque" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "CardSurface.cginc"
            float4 _FoilView;
            float _FoilTier, _DuelLightPhase;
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
            half4 frag(Data i):SV_Target {
                float2 p=abs(i.uv-.5)*2.;
                half3 c=tex2D(_MainTex,i.uv).rgb*_Color.rgb;
                if(_Mode<.5 || _Mode>2.5){
                    float d=MDDistance(i.uv);
                    if(_Mode>3.5)return MDSurface(i.uv,d,_FoilView,1.,c);
                    if(_Mode>2.5)return MDTrim(i.uv,d,_Finish);
                    clip(d);
                    if(_Finish>.5){
                        half4 ink=MDTrim(i.uv,d,_Finish);
                        c=lerp(c,ink.rgb,ink.a);
                    }
                    if(_FoilTier>.5){
                        half4 coat=MDSurface(i.uv,d,float4(_FoilTier,0.,0.,_DuelLightPhase),0.,c);
                        c=lerp(c,coat.rgb,.58*coat.a);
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