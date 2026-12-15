Shader "MemeDuel/Illustrations/SpotlightArt"
{
    Properties
    {
        _MainTex("Art", 2D) = "white" {}
        _ClipMask("Hand-traced contour", 2D) = "white" {}
        _Motion("Visible time, opacity", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ PROFILE_ATLAS PROFILE_HOMECOMING PROFILE_CHAIR PROFILE_BIGCAT PROFILE_TRAFFIC PROFILE_REPLY PROFILE_SIGH PROFILE_SMILE PROFILE_STAMP PROFILE_CHICKEN PROFILE_TROPHY PROFILE_FLEX_CAT PROFILE_NINE_LIVES PROFILE_THUMBS_UP PROFILE_ROAST PROFILE_TEAM_HORSE PROFILE_SANDALS
            #include "UnityCG.cginc"

            sampler2D _MainTex, _ClipMask;
            float4 _Motion;
            struct Interpolated { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };

            Interpolated vert(appdata_img v)
            {
                Interpolated o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            float pulse(float t, float a, float b, float c)
            {
                return smoothstep(a,b,t)*(1.-smoothstep(b,c,t));
            }

            float oval(float2 p, float2 centre, float2 radius)
            {
                float2 q = (p-centre)/radius;
                return 1.-smoothstep(.15,1.,dot(q,q));
            }

            float2 rotateAt(float2 p, float2 pivot, float radians)
            {
                float s,c;
                sincos(radians,s,c);
                p -= pivot;
                return pivot + float2(c*p.x - s*p.y, s*p.x + c*p.y);
            }

            float2 royal(float2 px, float t)
            {
                float inhale = pulse(t,.026,.375,.85);
                float chin = pulse(t,.13,.305,.54);
                float tip = pulse(t,.225,.553,.964);
                float glance = pulse(t,.033,.106,.341) - .74*pulse(t,.32,.462,.848);
                float ear = pulse(t,.044,.12,.219) - .41*pulse(t,.189,.24,.32);
                float fan = pulse(t,.43,.542,.66) - .4*pulse(t,.634,.69,.77);
                float sway = sin(7.1*t)*sin(3.14159265*t);

                // The tassels hang from fixed knots. The can and cushion stay planted.
                float tail = smoothstep(492.,576.,px.y)*(1.-smoothstep(11.,24.,abs(px.x-91.)));
                tail -= .81*smoothstep(512.,581.,px.y)*(1.-smoothstep(13.,28.,abs(px.x-362.)));
                tail += .71*smoothstep(441.,522.,px.y)*(1.-smoothstep(13.,24.,abs(px.x-531.)));
                float2 q = px - float2(7.*sway*tail,0);
                float free = 1.-smoothstep(346.,386.,px.y)*(1.-smoothstep(184.,218.,px.x));
                float breath = inhale*(1.-smoothstep(211.,453.,q.y))*free;
                q.y += 3.08*breath;
                q.x -= .021*(q.x-310.)*inhale*free*pulse(q.y,145.,238.,406.);
                float head = (1.-smoothstep(137.,183.,q.y))*(1.-smoothstep(63.,101.,abs(q.x-315.)));
                q = rotateAt(q,float2(315.,164.),head*(.061*tip-.03*chin));
                q.y -= head*(3.73*chin-.97*tip);

                float left = oval(q,float2(255.,45.),float2(23.,34.));
                float right = oval(q,float2(371.,44.),float2(24.,33.));
                q = rotateAt(q,float2(272.,78.),-.12*ear*left);
                q = rotateAt(q,float2(350.,76.),.116*fan*right);

                // A sub-pixel glance stays inside the original painted eyelids.
                float eyes = oval(q,float2(291.,106.),float2(13.,7.))
                           + oval(q,float2(340.,106.),float2(13.,7.));
                q.x += 1.14*eyes*glance;
                q.y += eyes*(q.y-106.)*.087*chin;
                return q;
            }

            float2 bearer(float2 px, float t)
            {
                float a = pulse(t,0.,.244,.478);
                float b = pulse(t,.462,.67,.947);
                float release = pulse(t,.236,.463,.63) + .53*pulse(t,.69,.857,1.);
                float load = a+.75*b;
                float roll = a-b;

                // Locked hands and planet share one transform. The shoulders absorb
                // the load progressively down to the knee and the fixed stone ledge.
                float top = 1.-smoothstep(205.,377.,px.y);
                float2 q = px - top*float2(2.95*roll,8.3*load-3.25*release);
                q = rotateAt(q,float2(301.,194.),.0157*roll*top);
                float lean = pulse(q.y,212.,312.,385.);
                q.x += 3.39*roll*lean;
                q.y -= 1.9*load*lean;
                float head = oval(q,float2(270.,231.),float2(39.,42.));
                q = rotateAt(q,float2(281.,259.),head*(.049*load-.026*release));
                q.y -= 1.93*load*head;
                q.y += 1.12*roll*oval(q,float2(310.,216.),float2(23.,14.));
                q.x -= 3.21*roll*oval(q,float2(378.,418.),float2(29.,23.));
                return q;
            }

            float2 homecoming(float2 px, float t)
            {
                px.y += 6.;
                float lift = pulse(t,.013,.209,.403);
                float land = pulse(t,.24,.459,.779);
                float stride = pulse(t,.055,.376,.907);
                float rise = pulse(t,.46,.722,.974);
                float twitch = pulse(t,.428,.546,.705);
                float tail = pulse(t,.082,.374,.692) - .68*pulse(t,.563,.769,.997);

                // Raise and settle the leading foot. Keep the heel behind it planted.
                // The lifted paw is below the other heel. Let the whole toe move as
                // one piece there, so the raised foot keeps its rounded outline.
                float leg = 1.-smoothstep(14.,38.,abs(px.x-(.235*px.y+187.)));
                float front = smoothstep(375.,553.,px.y)*lerp(leg,1.,smoothstep(532.,554.,px.y));
                float rear = oval(px,float2(355.,513.),float2(23.,64.));
                float2 q = px + front*float2(5.6*lift-1.6*stride, 13.6*lift);
                q = rotateAt(q,float2(322.,558.),.044*lift*front);
                q.y += rear*5.9*rise;
                float balance = 1.-smoothstep(302.,489.,q.y);
                q -= balance*float2(4.9*stride-2.3*rise,5.35*land-2.15*lift-2.78*rise);

                float swish = smoothstep(245.,319.,q.y)*(1.-smoothstep(173.,221.,q.x));
                q = rotateAt(q,float2(199.,263.),-.194*swish*tail);
                float head = (1.-smoothstep(239.,316.,q.y))*smoothstep(159.,227.,q.x);
                q = rotateAt(q,float2(296.,246.),head*(.035*lift-.029*land));
                q.y -= head*(1.66*land-.71*rise);
                q = rotateAt(q,float2(357.,116.),-.127*twitch*oval(q,float2(383.,78.),float2(37.,44.)));
                float eyes = oval(q,float2(255.,199.),float2(16.,13.))
                           + oval(q,float2(331.,198.),float2(16.,13.));
                q.x += eyes*(1.34*lift-.56*land);
                return q;
            }

            float2 chair(float2 px, float t)
            {
                float breathe = pulse(t,.03,.443,.98);
                float drowse = pulse(t,.067,.369,.728);
                float blink = pulse(t,.207,.353,.516);
                float rouse = pulse(t,.444,.659,.946);
                float ear = pulse(t,.503,.593,.68) - .38*pulse(t,.656,.73,.825);
                // Sunk into the chair, with a slow nod over the crossed paws.
                float2 q = px;
                q.x -= .023*breathe*(px.x-299.)*pulse(px.y,176.,287.,451.);
                q.y += 3.42*breathe*(1.-smoothstep(200.,422.,px.y));
                float head = (1.-smoothstep(185.,289.,q.y))*(1.-smoothstep(111.,161.,abs(q.x-301.)));
                q = rotateAt(q,float2(303.,236.),head*(.052*drowse-.022*rouse));
                q.y -= head*(10.45*drowse-2.7*rouse);
                q = rotateAt(q,float2(372.,63.),.171*ear*oval(q,float2(394.,42.),float2(49.,51.)));
                q = rotateAt(q,float2(230.,65.),-.032*rouse*oval(q,float2(193.,39.),float2(39.,43.)));
                // Follow the angle of each eyelid. A smooth falloff keeps the
                // surrounding fur in order, even at the deepest point of the blink.
                bool left = q.x<306.;
                float dx = q.x-(left ? 260. : 352.);
                float dy = q.y-(left ? 139.+.18*dx : 137.-.19*dx);
                float lid = (1.-smoothstep(16.,36.,abs(dx)))*exp2(-.009*dy*dy);
                q.y += dy*lid*(.83*blink-.12*rouse);
                float toes = oval(q,float2(542.,451.),float2(45.,53.));
                q = rotateAt(q,float2(509.,469.),.087*rouse*toes);
                q.y += 3.35*drowse*oval(q,float2(315.,472.),float2(89.,63.));
                return q;
            }

            float2 bigCat(float2 px, float t)
            {
                float start = pulse(t,.032,.172,.389);
                float pause = pulse(t,.149,.382,.804);
                float sigh = pulse(t,.395,.635,.997);
                float drift = pulse(t,.082,.326,.899);
                float fidget = pulse(t,.27,.472,.65) - .67*pulse(t,.571,.727,.968);
                float tail = pulse(t,.156,.413,.688)-.64*pulse(t,.613,.789,1.);
                // The belly settles a beat after the stare. Both hind feet stay anchored.
                float2 q = px;
                float seat = 1.-smoothstep(282.,493.,px.y);
                q.x += seat*(5.33*drift-2.45*sigh);
                q.y -= seat*(4.7*start+2.2*pause-1.9*sigh*smoothstep(4.,86.,px.y));
                q.x -= .021*pause*(q.x-317.)*pulse(q.y,167.,294.,469.);
                float head = 1.-smoothstep(133.,232.,q.y);
                q = rotateAt(q,float2(296.,158.),head*(-.057*pause+.023*sigh));
                float eyes = oval(q,float2(255.,81.),float2(16.,12.))
                           + oval(q,float2(314.,75.),float2(15.,13.));
                q += eyes*float2(1.31*start-.87*pause,.8*start);
                float paw = oval(q,float2(291.,381.),float2(54.,76.));
                q = rotateAt(q,float2(264.,309.),.103*fidget*paw);
                q.y += paw*(2.6*start+2.24*fidget);
                q.x += 2.45*fidget*oval(q,float2(477.,312.),float2(39.,47.));
                q = rotateAt(q,float2(114.,519.),-.158*tail*oval(q,float2(150.,561.),float2(49.,45.)));
                return q;
            }

            #include "SpotlightScenes.cginc"
            #include "SpotlightEncore.cginc"

            half4 frag(Interpolated i) : SV_Target
            {
                float2 px = float2(i.uv.x,1.-i.uv.y)*600.;
                #if defined(SPOTLIGHT_ENCORE)
                    float2 q = encorePoint(px,_Motion.x);
                #elif defined(PROFILE_SMILE)
                    float2 q = smile(px,_Motion.x);
                #elif defined(PROFILE_STAMP)
                    float2 q = silverback(px,_Motion.x);
                #elif defined(PROFILE_CHICKEN)
                    float2 part = mealPart(px);
                    float2 q = goldenChicken(px,part,_Motion.x);
                #elif defined(PROFILE_TROPHY)
                    float2 q = prizeCup(px,_Motion.x);
                #elif defined(PROFILE_TRAFFIC) || defined(PROFILE_REPLY)
                    float2 q = px;
                #elif defined(PROFILE_SIGH)
                    float2 q = sigh(px,_Motion.x);
                #elif defined(PROFILE_ATLAS)
                    float2 q = bearer(px,_Motion.x);
                #elif defined(PROFILE_HOMECOMING)
                    float2 q = homecoming(px,_Motion.x);
                #elif defined(PROFILE_CHAIR)
                    float2 q = chair(px,_Motion.x);
                #elif defined(PROFILE_BIGCAT)
                    float2 q = bigCat(px,_Motion.x);
                #else
                    float2 q = royal(px,_Motion.x);
                #endif
                float2 uv = float2(q.x,600.-q.y)/600.;
                #if defined(PROFILE_CHICKEN)
                    // Derivatives across two independently moving pieces can select
                    // a very coarse mip. A rigid rotation preserves the pixel footprint.
                    half4 color = tex2Dgrad(_MainTex,uv,ddx(i.uv),ddy(i.uv));
                #else
                    half4 color = tex2D(_MainTex,uv);
                #endif
                // IMGUI composites in display space, including in Linear projects.
                #ifndef UNITY_COLORSPACE_GAMMA
                    color.rgb = LinearToGammaSpace(color.rgb);
                #endif
                #if defined(SPOTLIGHT_ENCORE)
                    half coverage = encoreAlpha(px,q,uv,_Motion.x,color.rgb);
                #elif defined(PROFILE_SMILE)
                    half coverage = smileCoverage(q,color.rgb);
                #elif defined(PROFILE_STAMP)
                    half coverage = stampCoverage(q,color.rgb);
                #elif defined(PROFILE_CHICKEN)
                    half coverage = chickenCoverage(q,part,color.rgb);
                    color.rgb = saturate(1.-(1.-color.rgb)/max(.28,coverage));
                #elif defined(PROFILE_TROPHY)
                    half coverage = trophyCoverage(q,color.rgb);
                    color.rgb = saturate(1.-(1.-color.rgb)/max(.38,coverage));
                    color.rgb = polish(q,color.rgb,_Motion.x);
                #elif defined(PROFILE_TRAFFIC)
                    color.rgb = traffic(px,_Motion.x,color.rgb);
                    half coverage = smoothstep(0.,24.,insetDistance(px,46.))*smoothstep(0.,66.,px.y);
                #elif defined(PROFILE_REPLY)
                    color.rgb = reply(px,_Motion.x,color.rgb);
                    half coverage = smoothstep(0.,1.7,insetDistance(px,22.));
                #elif defined(PROFILE_SIGH)
                    half coverage = tex2Dbias(_ClipMask,float4(uv,0.,1.25)).a;
                    if (px.y > 450.) coverage = max(coverage,captionCoverage(uv,color.rgb));
                #elif defined(PROFILE_HOMECOMING) || defined(PROFILE_CHAIR) || defined(PROFILE_BIGCAT)
                    // A softer alpha edge follows the focus of the photographed fur.
                    half coverage = tex2Dbias(_ClipMask,float4(uv,0.,.78)).a;
                #else
                    half coverage = tex2D(_ClipMask,uv).a;
                #endif
                #if defined(PROFILE_ATLAS)
                    // Dissolve into the clouds where the print cuts off the planet.
                    float side = (q.x-300.)/300.;
                    float sky = q.y*(1.+.72*side*side)+16.*(color.b-color.r)+12.*color.g;
                    coverage *= smoothstep(0.,89.,sky)*smoothstep(0.,27.,q.y)
                              * (1.-smoothstep(572.,600.,q.y));
                #elif defined(PROFILE_BIGCAT)
                    // A feathered edge follows the ears cropped by the photo.
                    coverage *= smoothstep(0.,10.,min(px.y,q.y));
                #endif
                color.a *= coverage * _Motion.y;
                return color;
            }
            ENDCG
        }
    }
}
