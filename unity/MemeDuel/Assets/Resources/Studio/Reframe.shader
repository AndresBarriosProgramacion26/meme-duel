Shader "MemeDuel/Reframe"
{
    Properties {
        _MainTex("Original",2D)="white"{}
        _Light("Backdrop",Float)=0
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
            float4 _MainTex_TexelSize,_Sheet;
            float _Light;
            half3 sampleEdge(float2 p,float level){
                half4 c=tex2Dlod(_MainTex,float4(saturate(p),0,level));
                half3 tint=lerp(half3(.002731,.004025,.019382),half3(.930111,.938686,.973445),_Light);
                return c.rgb+tint*(1.-c.a);
            }
            half4 frag(v2f_img i):SV_Target{
                // A single isotropic transform. Extend only outside the source footprint.
                float2 p=(i.uv-.5-_Sheet.zw)/_Sheet.xy+.5;
                float2 box=saturate(p);
                float2 delta=(p-box)*_Sheet.xy;
                float gap=length(delta);
                float level=max(0.,log2(_MainTex_TexelSize.z/(_Sheet.x*600.)));
                if(gap<.000001) return half4(sampleEdge(p,level),1);
                // Spread the actual edge colours, never mirror letters, faces or logos.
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
