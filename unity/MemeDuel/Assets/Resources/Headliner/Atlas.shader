Shader "MemeDuel/Atlas"
{
    Properties
    {
        _Ink("Contour", Color) = (0.055,0.047,0.13,1)
        _Accent("Outfit accent", Color) = (.325,1,.741,1)
        _Charge("Battery", Range(0,1)) = 1
        _Sweep("Scan", Range(0,1)) = 0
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

            uniform half4 _Accent;
            uniform half _Charge;
            uniform half _Sweep;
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
                i.local = float3(v.vertex.x,-v.vertex.z,v.vertex.y);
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
            half4 toon(Screen i) : SV_Target
            {
                // The authored palette is sRGB. Work perceptually, then output linear once.
                half3 n = normalize(i.n);
                half3 v = normalize(i.view);
                half3 key = half3(-.474, .695, .541);
                half diffuse = dot(n, key);
                half facing = saturate(dot(n,v));
                half rim = pow(1 - facing, 2.5h);
                half3 base = i.finish < -.5h ? calico(i.local / float3(1.485,1.536,1.502)) : i.paint.rgb;
                half3 shadow = base * half3(.50,.43,.72) + half3(.014,.014,.041);
                half3 bright = base * half3(1.09,1.06,1.03) + half3(.016,.019,.022);
                half band = smoothstep(-.145,.025,diffuse);
                half3 rgb = lerp(shadow, bright, .43*band + .57*saturate(.46+.70*diffuse));
                half gloss = saturate(i.finish);
                half glint = dot(n,normalize(key+v));
                half3 reflected = reflect(-v,n);
                half3 edge = lerp(half3(.16,.95,.93),half3(1,.16,.48),smoothstep(-.5,.75,n.x));
                half cutoff = smoothstep(.34,.47,reflected.y)*(1-smoothstep(.61,.93,reflected.y));
                half window = .27*cutoff+.153*smoothstep(.91,.95,abs(reflected.x));
                rgb += (.19*pow(saturate(glint),11.) + .48*smoothstep(.962,.994,glint)) * gloss;
                rgb += half3(.74,.89,1)*window*gloss*gloss;
                rgb += edge*rim*(.33+.44*gloss);
                rgb += half3(.042,.053,.156)*saturate(-n.y);
                rgb = lerp(rgb,base,saturate(i.finish-1.));
                half lamp=step(2.5,i.finish);
                half charged=step(3.5,i.finish);
                half scan=1-smoothstep(.015,.146,abs(_Sweep*2.4-1.20-i.local.y-.31*i.local.x));
                rgb += scan*gloss*half3(.32,.4,.48)*(1-lamp);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb = GammaToLinearSpace(saturate(rgb));
                #endif
                half3 accent = max(_Accent.rgb,half3(.07,.067,.115));
                rgb = lerp(rgb,accent,.31*charged);
                rgb *= 1 + lamp*(.19+.30*_Charge)+charged*(.68*_Charge+.32*scan);
                return half4(rgb,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
