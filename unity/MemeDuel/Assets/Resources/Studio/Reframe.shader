Shader "MemeDuel/Reframe"
{
    Properties {
        _MainTex("Original",2D)="white"{}
        _Light("Backdrop",Float)=0
        _Fill("0 legacy, 1 edge colour, 2 solid",Float)=1
        _Tone("Linear colour and contrast",Vector)=(0,0,0,0)
        _Sheet("Extent",Vector)=(1,1,0,0)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize,_Sheet,_Tone;
            float _Light,_Fill;
            half3 matte(){
                return lerp(half3(.002731,.004025,.019382),half3(.930111,.938686,.973445),_Light);
            }
            half3 sampleEdge(float2 p,float level){
                half4 c=tex2Dlod(_MainTex,float4(saturate(p),0,level));
                return c.rgb+matte()*(1.-c.a);
            }
            half4 frag(v2f_img i):SV_Target{
                // A single isotropic transform. Extend only outside the source footprint.
                float2 p=(i.uv-.5-_Sheet.zw)/_Sheet.xy+.5;
                float2 box=saturate(p);
                float2 delta=(p-box)*_Sheet.xy;
                float gap=length(delta);
                float level=max(0.,log2(_MainTex_TexelSize.z/(_Sheet.x*600.)));
                if(gap<.000001) return half4(sampleEdge(p,level),1);
                if(_Fill>1.5) return half4(matte(),1);
                if(_Fill>.5){
                    // Flat paper extends as a single colour. Busy pictures use
                    // two small changes in value across a single angular field.
                    // No source texels are repeated outside the picture.
                    float t=dot(i.uv,float2(1.,.68));
                    float gain=smoothstep(.497,.503,t)+smoothstep(1.177,1.183,t)-1.;
                    return half4(saturate(_Tone.rgb*(1.+gain*.075*_Tone.a)),1);
                }
                // Only reproduce this effect for a saved v2 composition.
                float mip=level+log2(1+gap*121.);
                float2 r=.21*gap/_Sheet.xy;
                half3 result=.48*sampleEdge(box,mip);
                result+=.13*sampleEdge(box+float2(r.x,0),mip);
                result+=.13*sampleEdge(box-float2(r.x,0),mip);
                result+=.13*sampleEdge(box+float2(0,r.y),mip);
                result+=.13*sampleEdge(box-float2(0,r.y),mip);
                return half4(result,1);
            }
            ENDCG
        }
    }
}
