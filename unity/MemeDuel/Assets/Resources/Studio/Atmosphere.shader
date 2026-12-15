Shader "MemeDuel/Atmosphere"
{
    Properties {
        _Color("Colour",Color)=(1,1,1,1)
        _Kind("0=flat,1=shadow,2=ring,3=burst,4=stadium,5=dots",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Kind;
            struct App {float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct Data {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            Data vert(App v){Data o;o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;return o;}
            half4 frag(Data i):SV_Target{
                float2 p=i.uv*2.-1.;
                float d=length(p);
                float4 c=_Color;
                if(_Kind<.5){
                    c.a*=1.-smoothstep(.93,1.,max(abs(p.x),abs(p.y)));
                }else if(_Kind<1.5){
                    c.a*=pow(saturate(1-d*d),2.);
                }else if(_Kind<2.5){
                    float band=abs(d-.85);
                    c.a*=saturate(1.-band*8.)*(.35+.65*saturate(1.-band*41.));
                }else if(_Kind<3.5){
                    c.a*=pow(saturate(1-d),2.)*.72;
                }else if(_Kind<4.5){
                    float2 grid=frac(p*float2(76,42))-.5;
                    c.a*=.14+.32*saturate(1-dot(grid,grid)*12.);
                }else{
                    c.a*=1.-smoothstep(.55,.9,d);
                }
                return c;
            }
            ENDCG
        }
    }
}