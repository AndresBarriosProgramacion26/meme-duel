Shader "MemeDuel/CollectorView"
{
    Properties {
        _MainTex("Printed ink",2D)="white"{}
        _Subject("Subject coverage",2D)="black"{}
        _HasSubject("Use coverage",Float)=0
        _Relief("Raised varnish",Range(0,1))=1
        _FoilView("Stock, light, clock",Vector)=(0,0,0,0)
    }
    SubShader
    {
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "CardSurface.cginc"
        sampler2D _MainTex;
        float4 _FoilView;
        float4x4 _Lens;
        struct App {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 wall:TEXCOORD1;};
        struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 n:TEXCOORD1;float2 wall:TEXCOORD2;float3 world:TEXCOORD3;};
        V vert(App v){
            V o;
            o.p=mul(_Lens,mul(unity_ObjectToWorld,v.p));
            o.uv=v.uv;
            o.n=normalize(mul((float3x3)unity_ObjectToWorld,v.n));
            o.world=mul(unity_ObjectToWorld,v.p).xyz;
            o.wall=v.wall;
            return o;
        }
        ENDCG
        Pass {
            // Contact shadow projected behind the card. Penumbra grows with
            // the distance of the raised edge from the virtual tabletop.
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment shadow
            half4 shadow(V i):SV_Target {
                float d=MDDistance(i.uv);
                float lift=saturate(dot(i.uv-.5,_FoilView.yz)*1.5+.5);
                return half4(MDScreen(half3(.014,.031,.084)),smoothstep(0.,.061+lift*.033,d)*(.80-.43*lift));
            }
            ENDCG
        }
        Pass {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment front
            half4 front(V i):SV_Target {
                float grade=_FoilView.x;
                float3 N=normalize(i.n);
                float3 eye=normalize(-i.world);
                float3 lamp=normalize(float3(-.47,.76,1.16));
                float3 H=normalize(lamp+eye);
                float spec=pow(saturate(dot(N,H)),36.);
                if(i.wall.x>.5){
                    // A cut paper core between two very thin coloured skins.
                    float t=i.wall.y;
                    float coreMask=smoothstep(.19,.27,t)*(1.-smoothstep(.76,.88,t));
                    half3 core=lerp(half3(.09,.11,.19),half3(.81,.77,.68),coreMask);
                    if(grade>1.5&&t<.22)core=grade>2.5?half3(.97,.71,.22):half3(.51,.78,.98);
                    return half4(MDScreen(saturate(core*(.46+.54*saturate(dot(N,lamp)))+spec*.47)),1.);
                }
                half3 colour=tex2D(_MainTex,i.uv).rgb;
                float d=MDDistance(i.uv);
                if(grade>1.5){
                    half4 trim=MDTrim(i.uv,d,grade-1.);
                    colour=lerp(colour,trim.rgb,trim.a);
                }
                if(grade>.5){
                    float4 optics=_FoilView;
                    optics.yz+=eye.xy*.19;
                    half4 coat=MDSurface(i.uv,d,optics,1.,colour);
                    colour=lerp(colour,coat.rgb,coat.a);
                }
                // Matte paper receives a small low-frequency change in exposure.
                // No painted highlight crosses the rules or statistics.
                float turn=saturate(length(_FoilView.yz));
                float key=dot(N,lamp);
                colour*=1.+turn*((key-.78)*.143+dot(eye.xy,N.xy)*.19);
                float lip=1.-smoothstep(.0001,.0058,d);
                colour+=MDScreen(half3(.36,.29,.18))*lip*spec;
                return half4(colour,1.);
            }
            ENDCG
        }
    }
}