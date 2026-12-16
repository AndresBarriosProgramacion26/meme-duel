Shader "MemeDuel/Spall"
{
    Properties {
        _Color("Energy",Color)=(1,.57,.18,1)
        _Kind("Fragments",Float)=1
        _Burst("Seconds, radius, height, travel",Vector)=(0,1,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent+7" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Burst,_Color;
            struct App { float4 pos:POSITION; float4 flight:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; half4 color:COLOR; };
            Vary vert(App v) {
                Vary o;
                float a=v.flight.x;
                float speed=v.flight.y,life=v.flight.z,r=v.flight.w;
                float delay=.052*r;
                float t=saturate((_Burst.x-delay)/life);
                float ease=t*(2.-t);
                float spin=a+t*(7+21*r);
                float2 axis=float2(cos(a),sin(a));
                float2 sn=float2(cos(spin),sin(spin));
                float3 q=v.pos.xyz*_Burst.y*(1.-t*t);
                q.xy=float2(dot(q.xy,float2(sn.x,-sn.y)),dot(q.xy,sn.yx));
                float h=sin(.73*spin);
                q.yz=float2(q.y*cos(.73*spin)-q.z*h,q.y*h+q.z*cos(.73*spin));
                float3 centre=0;
                centre.xz=axis*(.20+(.8+speed*ease)*_Burst.w);
                centre.y=.075+4*t*(1.-t)*life*life*6.95*_Burst.z;
                o.pos=UnityObjectToClipPos(float4(centre+q,1));
                float light=saturate(h*.78+.12+q.y*3);
                float3 c=lerp(float3(.012,.021,.067),float3(.69,.81,.87),light);
                c+=_Color.rgb*(.17+.87*step(.68,r))*(1.-ease);
                o.color=half4(c,(1.-smoothstep(.57,.97,t))*smoothstep(0.,.035,t));
                return o;
            }
            half4 frag(Vary i):SV_Target { return i.color; }
            ENDCG
        }
    }
}
