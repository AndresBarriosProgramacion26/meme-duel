Shader "MemeDuel/Fracture"
{
    Properties {
        _Color("Energy",Color)=(1,.5,.14,1)
        _Kind("Landing",Float)=0
        _Extent("Reveal, opacity, heat, age",Vector)=(1,1,0,1)
        _Placement("Centre, scale, half",Vector)=(0,0,1,1)
    }
    SubShader {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color,_Extent,_Placement;
            float _Kind;
            struct App { float4 pos:POSITION; float4 strip:TEXCOORD0; };
            struct Vary { float4 pos:SV_POSITION; float4 strip:TEXCOORD0; float2 xy:TEXCOORD1; };
            Vary vert(App v) {
                Vary o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.xy=_Placement.xy+v.pos.xz*_Placement.z;
                o.strip=v.strip;
                return o;
            }
            half4 frag(Vary i):SV_Target {
                float2 d=abs(i.xy);
                float limit=min(12.69-d.x-d.y,min(8.935-d.x,4.905-d.y));
                if(_Placement.w!=0)limit=min(limit,i.xy.y*_Placement.w-.023);
                float s=i.strip.x;
                float aa=clamp(fwidth(s)*.55,.016,.36);
                float p=_Extent.x-i.strip.y;
                float reveal=smoothstep(-.014,.035,p);
                clip(min(limit,reveal-.001));
                float v=i.strip.z;
                float grain=sin(v*41.52)*sin(v*17.3);
                float fissure=abs(s)+.035*grain;
                float width=.41+.077*sin(7.5*v)+.028*grain;
                float trench=1-smoothstep(width-aa,width+aa,fissure);
                float edge=1-smoothstep(width+.05-aa,width+.17+aa,fissure);
                float facet=saturate(.45+sign(s)*i.strip.w*.59);
                float ridge=.32+.54*facet+.09*sin(v*23.05);
                float sheen=1-smoothstep(.5,1.,fissure);
                float heat=_Extent.z;
                float front=1-smoothstep(.04,.38,p);
                float hot=saturate(heat*(.62+front+.23*grain));
                float seam=1-smoothstep(.035,.21+aa,abs(s-.09*sin(v*19.)));
                float3 rock=lerp(float3(.013,.022,.065),float3(.41,.61,.74),ridge*edge);
                rock=lerp(rock,float3(.006,.006,.019),trench);
                float3 ink=_Color.rgb;
                rock+=ink*((.28+.44*seam)*hot+(1.-_Kind)*.15*_Extent.x*seam);
                rock+=ink*(edge-trench)*(.38+.44*front)*hot;
                rock+=float3(1,.91,.61)*seam*hot*hot;
                float opacity=saturate(edge*.82+trench+sheen*.32)*_Extent.y*reveal;
                return half4(rock,opacity);
            }
            ENDCG
        }
    }
}
