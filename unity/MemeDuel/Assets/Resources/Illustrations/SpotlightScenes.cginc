// All positions refer to the shipped 600 px prints with the origin at the top left.
// Rounded frame for the two scenes where the full picture is part of the joke.
float insetDistance(float2 p, float radius)
{
    float2 d = abs(p - 300.) - (300. - radius);
    return radius - length(max(d, 0.)) - min(max(d.x, d.y), 0.);
}

#if defined(PROFILE_TRAFFIC)
// A band of light follows an existing exposure streak. Perspective increases the
// speed and spread at the near end. No source pixel is moved.
float headlight(float2 p, float2 farEnd, float2 nearEnd, float t, float begin, float end)
{
    float u = saturate((t - begin)/(end - begin));
    float amount = smoothstep(0.,.14,u)*(1.-smoothstep(.84,1.,u));
    float2 dir = normalize(nearEnd-farEnd);
    float2 at = lerp(farEnd,nearEnd,u*(.47+.53*u));
    float2 v = p-at;
    float2 d = float2(dot(v,dir),dot(v,float2(-dir.y,dir.x)));
    float width = lerp(1.65,4.6,u);
    float extent = lerp(13.,34.,u)*(1.-.58*smoothstep(-4.,8.,d.x));
    float2 core = d / float2(extent,width);
    float2 halo = d / float2(1.45*extent,3.7*width);
    return amount*(2.06*exp2(-dot(core,core))+.67*exp2(-dot(halo,halo)));
}

half3 traffic(float2 p, float t, half3 base)
{
    float a = pulse(t,.021,.215,.44);
    float b = pulse(t,.19,.376,.62);
    float c = pulse(t,.38,.612,.895);
    float d = pulse(t,.55,.779,.966);
    float3 light = 0.;
    if (p.x < 287. && p.y > 280.)
    {
        float cool = headlight(p,float2(188.,306.),float2(2.,423.),t,.011,.64)
                   + headlight(p,float2(179.,358.),float2(43.,492.),t,.21,.801)
                   + headlight(p,float2(69.,409.),float2(11.,469.),t,.064,.48);
        float hot = headlight(p,float2(222.,338.),float2(39.,489.),t,.109,.769)
                  + headlight(p,float2(158.,455.),float2(43.,562.),t,.39,.938);
        // The wet road catches a broader, softer echo of the near headlights.
        float2 puddle = p - float2(222.-(p.y-388.)*.355,392.+128.*smoothstep(.27,.78,t));
        puddle /= float2(27.,70.);
        float reflection = exp2(-dot(puddle,puddle))*pulse(t,.195,.535,.886);
        float glint = headlight(p,float2(213.,415.),float2(161.,566.),t,.475,.937);
        float beam = oval(p,float2(238.,392.),float2(37.,36.))*b
                   + oval(p,float2(261.,323.),float2(26.,40.))*(a+.64*c);
        float3 road = float3(.59,.841,1.)*(cool+.8*reflection+.35*glint)
                    + float3(1.,.837,.45)*(hot+.81*beam);
        light += road*(1.-smoothstep(253.,286.,p.x))*smoothstep(284.,310.,p.y);
    }
    // Lamp glass and brake lamps only. Keep the crowd and the central flare static.
    float lamps = a*oval(p,float2(76.,129.),float2(31.,31.))
                + c*oval(p,float2(453.,166.),float2(29.,29.))
                + d*oval(p,float2(229.,176.),float2(34.,21.));
    float brakes = (oval(p,float2(417.,468.),float2(17.,21.))
                  + oval(p,float2(477.,469.),float2(15.,20.)))*(b+.65*d)
                  + oval(p,float2(432.,383.),float2(12.,7.))*a;
    light += float3(.49,.364,.081)*lamps + float3(1.07,.105,.053)*brakes;
    return base + (1.-base)*(1.-exp2(-light));
}
#endif

#if defined(PROFILE_REPLY)
// Draw just the three dots inside the white balloon. The first and last beats
// belong to the upper speaker, with a delayed answer in the lower panel.
half3 reply(float2 p, float t, half3 base)
{
    bool upper = p.y < 300.;
    float2 d = p - (upper ? float2(134.,123.) : float2(446.,376.));
    float n = clamp(floor(d.x/39.+.5),-1.,1.);
    d.x -= n*39.;
    float phase = t - .063*(n+1.);
    float active = upper ? pulse(phase,.033,.136,.24)+pulse(phase,.605,.715,.827)
                         : pulse(phase,.321,.428,.538);
    float s = t - .025*(n+1.);
    float alpha = upper
        ? smoothstep(.017,.128,s)*(1.-smoothstep(.323,.458,s))
        + smoothstep(.559,.673,s)*(1.-smoothstep(.823,.945,s))
        : smoothstep(.26,.375,s)*(1.-smoothstep(.608,.741,s));
    float radius = (10.3+2.27*active)*smoothstep(0.,.71,alpha);
    d.y += 11.9*active - 4.2*(1.-alpha);
    float rim = length(d)-radius;
    half3 ink = half3(.151,.081,.121);
    half3 accent = upper ? half3(.844,.241,.102) : half3(.309,.257,.591);
    half3 fill = lerp(ink,accent,active*(1.-smoothstep(-2.8,-1.2,rim)));
    return lerp(base,fill,alpha*(1.-smoothstep(-.83,.83,rim)));
}
#endif

#if defined(PROFILE_SIGH)
float2 sigh(float2 px, float t)
{
    // The breath reaches the chest before it lifts the jaw. After the exhale the
    // near forepaw drops against the belly. The printed caption stays registered.
    float inhale = pulse(t,.033,.346,.598);
    float yawn = pulse(t,.106,.412,.598);
    float relax = pulse(t,.383,.711,.981);
    float settle = pulse(t,.522,.796,.995);
    float2 q = px;
    float torso = 1.-smoothstep(256.,398.,q.y);
    q -= torso*float2(-2.6*inhale+2.12*relax,-5.6*inhale+4.04*relax);
    float chest = pulse(q.y,133.,271.,395.)*(1.-smoothstep(110.,217.,abs(q.x-359.)));
    q.x -= (.035*inhale-.018*relax)*(q.x-355.)*chest;
    q.y += (2.3*inhale-1.45*relax)*chest;
    float neck = 1.-smoothstep(141.,233.,q.y);
    q = rotateAt(q,float2(408.,190.),(.027*yawn-.023*relax)*neck);
    q.y -= neck*(3.17*relax-1.02*yawn);
    float nearPaw = oval(q,float2(460.,375.),float2(46.,71.));
    q += float2(1.32*settle,2.21*inhale-4.23*settle)*nearPaw;
    float farPaw = oval(q,float2(226.,268.),float2(53.,47.));
    q += float2(1.66*inhale,2.1*inhale-2.3*relax)*farPaw;
    q.y -= 2.28*settle*oval(q,float2(154.,355.),float2(66.,29.));
    q = rotateAt(q,float2(79.,332.),.064*(yawn-settle)*oval(q,float2(51.,383.),float2(63.,49.)));
    return q;
}

half captionCoverage(float2 uv, half3 color)
{
    // Use the white letters from this JPEG, including the ones over the paw.
    // Keep a few pixels of their own dark border when a bright ray passes behind.
    half glyph = smoothstep(.39,.93,min(color.r,min(color.g,color.b)));
    half3 nearby = tex2Dlod(_MainTex,float4(uv + float2(0.,2./600.),0.,2.6)).rgb;
    #ifndef UNITY_COLORSPACE_GAMMA
        nearby = LinearToGammaSpace(nearby);
    #endif
    half shadow = smoothstep(.36,.75,min(nearby.r,min(nearby.g,nearby.b)));
    return max(glyph,.67*shadow);
}
#endif

#if defined(PROFILE_SMILE)
// Keep the eye's original ellipse. The eyelids close into a shallow arc while the
// adjacent flat yellow band absorbs the change in height without folding the UVs.
float wink(float2 d, float close)
{
    if (abs(d.y)>=80.) return d.y;
    float amount = close*(1.-smoothstep(42.,79.,abs(d.x)));
    float x = min(abs(d.x),41.);
    float bias = amount*(3.-.004*x*x);
    float y = d.y+bias;
    float span = 48.-42.*amount;
    float dist = abs(y);
    // Both ends meet the untouched print at +/-80 px, even off the centreline.
    float room = 80.+sign(y)*bias-span;
    float src = min(1.,dist/span)*48.+max(0.,dist-span)*(32./room);
    return sign(y)*src;
}

float2 smile(float2 p, float t)
{
    float glance = pulse(t,.04,.215,.438) - .59*pulse(t,.51,.684,.9);
    float tilt = pulse(t,.075,.316,.664);
    float rebound = pulse(t,.334,.486,.84);
    float squash = pulse(t,.102,.226,.39) - .56*rebound + .31*pulse(t,.655,.788,.951);
    float2 zoom = float2(.948+.019*squash,.948-.037*squash);
    float2 centre = float2(300.+2.7*glance,300.+8.4*squash-5.1*rebound);
    float2 q = 300.+(p-centre)/zoom;
    q = rotateAt(q,float2(300.,323.),.041*tilt-.018*rebound);
    q.x -= 6.4*glance*oval(q,float2(300.,281.),float2(239.,183.));
    float corner = smoothstep(206.,435.,q.x)*pulse(q.y,318.,408.,492.);
    q.y += corner*(10.2*tilt+3.5*rebound);
    float closed = smoothstep(.233,.306,t)*(1.-smoothstep(.348,.463,t));
    float blink = pulse(t,.654,.715,.796);
    float left = q.x<300. ? 1. : 0.;
    float2 eye = float2(lerp(403.5,196.5,left),273.);
    q.y = eye.y + wink(q-eye,lerp(closed+.83*blink,.89*blink,left));
    return q;
}

half smileCoverage(float2 q, half3 print)
{
    // The two dark eyes and mouth are inside the emoji, not part of the matte.
    if (abs(q.x-300.)<157. && abs(q.y-318.)<145.) return 1.;
    float edge = min(min(q.x,q.y),600.-max(q.x,q.y));
    return smoothstep(.2,.84,print.r)*smoothstep(0.,1.4,edge);
}
#endif

#if defined(PROFILE_STAMP)
// The gorilla drums its chest twice. Each elbow leads its wrist while the
// shoulder responds a little later. The stamp, branches and type stay put.
float2 silverback(float2 p, float t)
{
    float left = pulse(t,.041,.196,.304) - .58*pulse(t,.218,.318,.452);
    float right = pulse(t,.26,.445,.557) - .6*pulse(t,.482,.57,.729);
    float impact = pulse(t,.275,.342,.508)+pulse(t,.532,.601,.804);
    float breath = pulse(t,.032,.217,.497)+.75*pulse(t,.333,.503,.963);
    float ease = pulse(t,.606,.761,.984);
    float lean = left-right+.21*ease;
    float2 q = p;
    float torso = oval(p,float2(295.,286.),float2(99.,155.));
    q.x -= (p.x-295.)*(.037*breath-.019*impact)*torso;
    q.y += (3.5*breath-4.2*impact-1.8*ease)*torso;
    float shoulders = oval(p,float2(296.,245.),float2(145.,89.));
    q = rotateAt(q,float2(296.,259.),.033*lean*shoulders);
    float elbowL = pulse(p.y,222.,280.,335.)*smoothstep(166.,232.,p.x)*(1.-smoothstep(283.,311.,p.x));
    float elbowR = pulse(p.y,220.,276.,333.)*smoothstep(293.,332.,p.x)*(1.-smoothstep(366.,437.,p.x));
    q = rotateAt(q,float2(183.,274.), .096*left*elbowL);
    q = rotateAt(q,float2(407.,269.),-.106*right*elbowR);
    q.x += 7.3*(left*elbowL-right*elbowR);
    float face = oval(p,float2(298.,193.),float2(57.,79.));
    q = rotateAt(q,float2(296.,226.),-.059*lean*face);
    q.y += (4.1*breath-2.65*impact)*face;
    float mouth = oval(q,float2(297.,204.),float2(23.,24.));
    q.y -= .121*(q.y-202.)*mouth*impact;
    return lerp(p,q,smoothstep(126.,146.,p.y));
}

half stampCoverage(float2 q, half3 print)
{
    // The dark pixels inside the teeth are part of the engraved image.
    if (abs(q.x-300.)<182. && abs(q.y-300.)<272.) return 1.;
    return smoothstep(.27,.76,min(print.r,min(print.g,print.b)));
}
#endif

#if defined(PROFILE_CHICKEN)
// Each boundary runs through the white gap between two pieces. The same test
// after the inverse transform prevents neighbouring crumbs from being duplicated.
float2 mealPart(float2 p)
{
    float x = p.x;
    float seam = 323.-11.*pulse(x,58.,111.,174.)+18.*pulse(x,168.,251.,367.)
                      -18.*pulse(x,372.,452.,526.)+6.*smoothstep(524.,558.,x);
    float bottom = step(seam,p.y);
    float split = lerp(374.,264.+30.*smoothstep(390.,435.,p.y),bottom);
    return float2(step(split,p.x),bottom);
}

float2 goldenChicken(float2 p, float2 part, float t)
{
    bool upper = part.y<.5;
    bool west = part.x<.5;
    // One short clockwise ripple. Each piece turns as a rigid cutout.
    float start = upper ? (west ? .021 : .143) : (west ? .394 : .268);
    float beat = pulse(t,start,start+.205,start+.438);
    float settle = pulse(t,start+.387,start+.472,start+.601);
    float2 pivot = upper ? (west ? float2(182.,225.) : float2(491.,218.))
                         : (west ? float2(145.,394.) : float2(431.,404.));
    float2 offset = upper ? (west ? float2(-6.,-21.) : float2(11.,-24.))
                          : (west ? float2(-11.,22.) : float2(12.,21.));
    float angle = upper ? (west ? -.055 : .073) : (west ? -.078 : .061);
    return rotateAt(p-offset*(beat+.138*settle),pivot,-angle*(beat-.22*settle));
}

half chickenCoverage(float2 q, float2 part, half3 print)
{
    if (any(part!=mealPart(q))) return 0.;
    return 1.-smoothstep(.5,.938,min(print.r,min(print.g,print.b)));
}
#endif

#if defined(PROFILE_TROPHY)
float2 prizeCup(float2 p, float t)
{
    p = 300.+(p-300.)*1.057;
    float tilt = .0238*pulse(t,.025,.234,.411) - .0163*pulse(t,.281,.476,.702)
               + .0076*pulse(t,.548,.721,.955);
    // A little spring in the stem, anchored above the engraved pedestal.
    return rotateAt(p,float2(299.,433.),tilt*(1.-smoothstep(387.,435.,p.y)));
}

half trophyCoverage(float2 q, half3 print)
{
    // Keep full-white specular streaks on the bowl, stem and nameplate.
    float x = abs(q.x-300.), y = q.y;
    float inside = 131.-y*(.061+y*(.0007+.0000016*y));
    if ((y>15. && y<300. && x<inside) || (y>280. && y<474. && x<15.) ||
        (y>466. && y<594. && x<85.)) return 1.;
    return 1.-smoothstep(.683,.965,min(print.r,min(print.g,print.b)));
}

half3 polish(float2 p, half3 print, float t)
{
    float light = pulse(t,.062,.351,.791);
    float x = p.x+.251*p.y - lerp(-134.,780.,smoothstep(.03,.804,t));
    float sheen = .6*exp2(-x*x*.00052)+.39*exp2(-x*x*.016);
    float2 emblem = p-float2(300.,112.);
    float blue = smoothstep(.07,.33,print.b-print.r);
    float phase = atan2(emblem.y,emblem.x+.001)+.008*length(emblem)-7.4*t;
    float glint = pow(saturate(cos(phase)),8.)*pulse(t,.206,.57,.916);
    float3 wash = lerp(float3(1.,.928,.736)*sheen*light,
                       float3(.71,.92,1.)*(glint*.81+sheen*.48*light),blue);
    return print+(1.-print)*wash*(1.-smoothstep(407.,453.,p.y));
}
#endif
