Shader "MemeDuel/Print"
{
    Properties {
        _MainTex("Surface",2D)="white"{}
        _Color("Colour",Color)=(1,1,1,1)
        _Mode("0=face,1=arena,2=screen",Float)=0
        _Sheen("Hologram",Float)=0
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
            float _Mode,_Sheen;
            struct App {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct Data {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            Data vert(App v){
                Data o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.uv=v.uv;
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
                }
                return half4(c,1);
            }
            ENDCG
        }
    }
}