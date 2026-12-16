Shader "MemeDuel/Print"
{
    Properties {
        _MainTex("Surface",2D)="white"{}
        _Color("Colour",Color)=(1,1,1,1)
        _Mode("0=face,1=arena,2=screen",Float)=0
        _Sheen("Hologram",Float)=0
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
            float _Mode,_Sheen,_Half,_Joint;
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
                if(_Mode<.5){
                    float2 q=max(p-float2(.897,.936),0.)*float2(1.,1.61);
                    clip(.103-length(q));
                    float a=frac(_Sheen*.86+.03);
                    float f=pow(saturate(1-abs(i.uv.x*.67+i.uv.y*.33-1.25*a)*5.7),2);
                    c+=f*step(.001,_Sheen)*half3(.15,.32,.31);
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