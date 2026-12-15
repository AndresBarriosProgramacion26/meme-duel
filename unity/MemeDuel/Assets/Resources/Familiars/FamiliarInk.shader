Shader "MemeDuel/FamiliarInk"
{
    Properties
    {
        _Ink("Contour", Color) = (0.055,0.047,0.13,1)
        _Fx("Impact", Color) = (1,1,1,0)
        _OutlineWidth("Contour scale", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+6" "DisableBatching"="True" }
        LOD 100
        // One geometry pass for a continuous silhouette, not a billboard outline.
        Pass
        {
            Cull Front
            ZWrite On
            CGPROGRAM
            #pragma vertex silhouette
            #pragma fragment ink
            #include "UnityCG.cginc"
            uniform float _OutlineWidth;
            uniform fixed4 _Ink;
            struct Vertex { float4 vertex : POSITION; float3 normal : NORMAL; float2 finish : TEXCOORD0; };
            struct Screen { float4 pos : SV_POSITION; };
            Screen silhouette(Vertex v)
            {
                Screen result;
                result.pos = UnityObjectToClipPos(v.vertex.xyz + v.normal * v.finish.x * _OutlineWidth);
                return result;
            }
            fixed4 ink(Screen i) : SV_Target { return _Ink; }
            ENDCG
        }

        Pass
        {
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex model
            #pragma fragment toon
            #pragma target 3.0
            #include "UnityCG.cginc"

            uniform fixed4 _Fx;
            struct Vertex { float4 vertex : POSITION; float3 normal : NORMAL; float2 finish : TEXCOORD0; fixed4 paint : COLOR; };
            struct Screen
            {
                float4 pos : SV_POSITION;
                half3 n : TEXCOORD0;
                half3 view : TEXCOORD1;
                half finish : TEXCOORD2;
                float3 local : TEXCOORD3;
                fixed4 paint : COLOR;
            };
            Screen model(Vertex v)
            {
                Screen i;
                i.pos = UnityObjectToClipPos(v.vertex);
                i.n = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
                i.view = lerp(-UnityObjectToViewPos(v.vertex.xyz), float3(0,0,1), unity_OrthoParams.w);
                i.finish = v.finish.y;
                i.local = v.vertex.xyz;
                i.paint = v.paint;
                return i;
            }
            // A world-independent calico mask keeps the fine locks sharp in close-ups.
            half3 calico(float3 p)
            {
                float x = p.x, y = p.y;
                float part = x+.026-.047*sin(12*y)-.019*sin(31*y+7*p.z);
                float contour = .244-.57*pow(abs(x),1.48)+.059*exp(-pow(abs((x-.023)/.066),2));
                float side = abs(x) + .76*y;
                float lock = (1-abs(frac(side*17.5+.72*abs(x))*2-1));
                float h = y-contour + .68*smoothstep(-.22,.30,p.z)
                    +(.024*lock+.009*cos(36*x)-.011*sin(27*x));
                float blend = max(.001,fwidth(h)*.75);
                float seam = max(.001,fwidth(part));
                half3 ginger=half3(1,.544,.082);
                half3 shale=half3(.205,.159,.265);
                float crown = saturate(y*3.25);
                float stripe = sin(45*abs(x) + y*32 - 11*p.z);
                float accent = smoothstep(.64,.84,stripe)*smoothstep(.08,.142,h)
                    *smoothstep(.11,.19,abs(x))*(1-smoothstep(.32,.42,abs(x)))*crown;
                ginger = lerp(ginger,half3(.83,.231,.092),.76*accent);
                shale = lerp(shale,half3(.095,.068,.169),.90*accent);
                half3 patch = lerp(ginger,shale,smoothstep(-seam,seam,part));
                float2 uv = float2((abs(x)-.32)/.11,(y+.079)/.058);
                float rosy = exp(-dot(uv,uv));
                half3 fur=lerp(half3(1,.925,.814),half3(1,.47,.44),.62*rosy);
                return lerp(fur,patch,smoothstep(-blend,blend,h));
            }
            fixed4 toon(Screen i) : SV_Target
            {
                // The authored palette is sRGB. Work perceptually, then output linear once.
                half3 n = normalize(i.n);
                half3 v = normalize(i.view);
                half3 key = half3(-.474, .695, .541);
                half diffuse = dot(n, key);
                half facing = saturate(dot(n,v));
                half rim = pow(1 - facing, 2.5h);
                half3 base = i.finish < -.5h ? calico(i.local) : i.paint.rgb;
                half3 shadow = base * half3(.63h,.55h,.71h) + half3(.024h,.009h,.038h);
                half3 bright = base * half3(1.07h,1.03h,.98h) + half3(.023h,.018h,.018h);
                half toonBand = smoothstep(-.19h,.13h,diffuse);
                half3 rgb = lerp(shadow,bright, .44h*toonBand + .56h*saturate(.45h+.66h*diffuse));
                half gloss = saturate(i.finish);
                half glint = dot(n,normalize(key+v));
                // Soft reflected key plus a smaller hard-edged glint for enamel and visor.
                rgb += (.16h * pow(saturate(glint),12.h) + .39h*smoothstep(.976h,.992h,glint)) * gloss;
                half3 edge = lerp(half3(.24h,.85h,1.h),half3(1.h,.22h,.61h),smoothstep(-.7h,.55h,n.x));
                rgb += edge * rim * (.28h+.38h*gloss);
                rgb += half3(.045h,.034h,.084h)*saturate(-n.y);
                rgb = lerp(rgb,base,saturate(i.finish-1.h));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb = GammaToLinearSpace(saturate(rgb));
                #endif
                return fixed4(lerp(rgb,_Fx.rgb,_Fx.a),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
