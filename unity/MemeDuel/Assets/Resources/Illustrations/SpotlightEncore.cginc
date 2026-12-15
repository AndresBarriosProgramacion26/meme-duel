// Each profile maps destination pixels back to the original 600 px Art JPEG.
// The origin is at the top left. The caller handles fades and reduced motion.

#if defined(PROFILE_FLEX_CAT)
#define SPOTLIGHT_ENCORE 1
// RL-E4. Frame the little silhouette, keeping both paws on the ground.
// The two elbows flex a beat apart, then hold together as the cat looks up.
float2 encorePoint(float2 px, float t)
{
    float coil = pulse(t,.02,.169,.315);
    float wide = pulse(t,.123,.31,.503);
    float hold = smoothstep(.256,.459,t)*(1.-smoothstep(.654,.953,t));
    float a = pulse(t,.113,.256,.464);
    float b = pulse(t,.246,.41,.603);
    float glance = pulse(t,.127,.346,.553) - .74*pulse(t,.416,.654,.879);
    float blink = pulse(t,.653,.721,.798);
    float2 p = float2(266.,418.)+(px-300.)*.51;
    float shoulders = 1.-smoothstep(426.,514.,p.y);
    float2 q = p - shoulders*float2(4.8*(a-b),6.1*coil-3.7*wide-5.2*hold);
    q.x -= (q.x-244.)*(.041*hold-.014*coil)*pulse(q.y,356.,423.,487.);
    float left = (1.-smoothstep(202.,235.,q.x))*(1.-smoothstep(355.,406.,q.y));
    float right = smoothstep(317.,352.,q.x)*(1.-smoothstep(386.,427.,q.y));
    q = rotateAt(q,float2(190.,380.),left*(.17*a-.102*hold+.056*coil));
    q = rotateAt(q,float2(329.,394.),right*(-.153*b+.058*hold-.043*coil));
    q.x += (4.5*wide+3.2*hold)*(oval(q,float2(155.,336.),float2(44.,58.))
                              - oval(q,float2(375.,367.),float2(35.,45.)));
    float head = oval(q,float2(282.,346.),float2(73.,66.));
    q = rotateAt(q,float2(277.,367.),head*(.073*glance-.025*hold));
    q.y += head*(2.3*hold-1.4*coil);
    float2 eye = q.x<288. ? float2(269.,348.) : float2(308.,349.);
    float eyes = (1.-smoothstep(7.,16.,abs(q.x-eye.x)))*exp2(-.019*(q.y-eye.y)*(q.y-eye.y));
    q.x += 1.74*glance*eyes;
    q.y += ((q.y-eye.y)*1.77*blink+.86*hold)*eyes;
    return q;
}

half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    // Key the pavement. Never key the white eyes or keep the ground shadow.
    if (abs(q.x-288.)<32. && abs(q.y-349.)<13.) return 1.;
    float gray = dot(print,half3(.3,.59,.11));
    float shade = smoothstep(512.,536.,q.y)*(1.-smoothstep(192.,310.,q.x));
    float coverage = 1.-smoothstep(.057,.283-.095*shade,gray);
    print *= lerp(.36,1.,coverage);
    return coverage;
}
#endif

#if defined(PROFILE_NINE_LIVES)
#define SPOTLIGHT_ENCORE 1
// MM-E2. Keep the room, the two gripping paws and the concrete ledge still.
// The hanging cat tries a pull-up, swings its back feet, and the observer nods.
float2 encorePoint(float2 p, float t)
{
    float effort = pulse(t,.021,.247,.431) + .59*pulse(t,.517,.697,.932);
    float drop = pulse(t,.261,.44,.613);
    float swing = pulse(t,.028,.253,.465) - .83*pulse(t,.345,.585,.8)
                + .31*pulse(t,.686,.821,.997);
    float2 q = p;
    if (p.y>326.)
    {
        float floorLock = 1.-smoothstep(534.,566.+.13*(p.x-182.),p.y);
        float free = (1.-smoothstep(54.,114.,abs(p.x-213.)))
                   * smoothstep(326.,401.,p.y)*floorLock;
        q = rotateAt(p,float2(216.,295.),.092*free*swing);
        q.y += (8.1*effort-4.3*drop)*free;
        // Displace parallel to the diagonal plaster seam where the swing crosses it.
        float seam = 1.-smoothstep(5.,36.,abs(p.y-.333*p.x-370.));
        q.y = lerp(q.y,p.y+.333*(q.x-p.x),seam);
        float kick = pulse(t,.171,.352,.52)-pulse(t,.44,.65,.833);
        float toes = smoothstep(461.,523.,q.y)*(1.-smoothstep(29.,58.,abs(q.x-210.)))*floorLock;
        q.y += toes*lerp(max(0.,-kick)*9.,max(0.,kick)*10.,smoothstep(197.,224.,q.x));
        q.x += toes*(q.x-211.)*.117*abs(kick);
    }
    else
    {
        float nod = pulse(t,.211,.421,.687)-.45*pulse(t,.52,.714,.951);
        float head = oval(p,float2(297.,108.),float2(53.,49.));
        float rail = smoothstep(278.,284.,p.x)*(1.-smoothstep(303.,315.,p.x));
        head *= lerp(1.,rail,1.-smoothstep(6.,17.,abs(p.y+.825*p.x-347.)));
        q = rotateAt(p,float2(319.,134.),.087*head*nod);
        q.y -= 3.65*head*nod;
    }
    return q;
}

half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    return smoothstep(0.,9.,insetDistance(p,42.));
}
#endif

#if defined(PROFILE_THUMBS_UP)
#define SPOTLIGHT_ENCORE 1
// TG-E3. Raise the paw from the elbow, hesitate, then give a tiny second push.
// The rest of the cat is cropped in the original, so lock those edges in place.
float2 encorePoint(float2 p, float t)
{
    float reach = smoothstep(.046,.314,t)*(1.-smoothstep(.702,.965,t));
    float push = pulse(t,.118,.277,.422)+.74*pulse(t,.48,.63,.748);
    float gulp = pulse(t,.108,.28,.512)-.67*pulse(t,.453,.702,.946);
    float quiver = sin(49.*t)*pulse(t,.219,.491,.744);
    float2 q = p;
    float paw = (1.-smoothstep(147.,196.,p.x))*(1.-smoothstep(427.,585.,p.y));
    q.y += paw*(21.4*reach+8.8*push+1.05*quiver);
    q.x -= paw*smoothstep(4.,86.,p.x)*(4.4*reach+2.4*push+1.48*quiver);
    float tip = oval(q,float2(119.,351.),float2(47.,70.));
    q = rotateAt(q,float2(117.,389.),-.113*push*tip);
    float face = smoothstep(177.,255.,q.x)*(1.-smoothstep(537.,597.,q.x))
               * smoothstep(14.,123.,q.y)*(1.-smoothstep(469.,594.,q.y));
    q.y -= 4.68*face*gulp;
    q.x += 2.1*face*gulp;
    float twitch = pulse(t,.352,.469,.592)-.3*pulse(t,.545,.64,.745);
    q = rotateAt(q,float2(316.,156.),-.047*twitch*oval(q,float2(273.,68.),float2(83.,118.)));
    float nose = oval(q,float2(397.,444.),float2(87.,72.));
    q.y += (2.6*push+1.18*quiver)*nose;
    float2 eye = q.x<431. ? float2(314.,307.) : float2(546.,336.);
    float d = q.y-eye.y-.132*(q.x-eye.x);
    float lid = (1.-smoothstep(33.,61.,abs(q.x-eye.x)))*exp2(-.00062*d*d);
    q.y += lid*(d*.207*push-2.14*gulp);
    q.x += lid*(1.37*gulp+.8*quiver);
    return q;
}

half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    // Only the catchlights already in the portrait glisten.
    float eyes = oval(q,float2(315.,305.),float2(64.,51.))
               + oval(q,float2(542.,337.),float2(62.,52.));
    float glint = pulse(t,.064,.273,.461)+pulse(t,.453,.616,.843);
    print += (1.-print)*smoothstep(.46,.772,print.b)*eyes*glint*.68;
    float crop = 166.-length(max(p-434.,0.));
    return tex2Dbias(_ClipMask,float4(uv,0.,1.31)).a*smoothstep(0.,48.,crop)
         * smoothstep(0.,6.,p.x);
}
#endif

#if defined(PROFILE_ROAST)
#define SPOTLIGHT_ENCORE 1
// CKG-E5. A roast drops into place. The breast settles first, then the tips
// of the drumsticks catch up. A warm reflection travels over the existing glaze.
float2 encorePoint(float2 p, float t)
{
    float lift = pulse(t,.02,.201,.369);
    float down = pulse(t,.286,.389,.533);
    float bounce = pulse(t,.397,.542,.724);
    float settle = pulse(t,.549,.7,.912);
    float drop = 31.*lift-5.6*down+5.7*bounce-1.8*settle;
    float2 q = p+float2(3.2*lift,drop);
    q = rotateAt(q,float2(271.,337.),.042*lift-.024*down+.012*bounce);
    float squash = pulse(t,.329,.401,.507)-.39*pulse(t,.444,.531,.652);
    q.y += (q.y-501.)*.027*squash;
    q.x -= (q.x-307.)*.016*squash;
    float lag = pulse(t,.16,.328,.414)-pulse(t,.367,.453,.565)
              + .38*pulse(t,.501,.604,.751);
    float nearTip = oval(q,float2(548.,193.),float2(94.,103.));
    float farTip = oval(q,float2(458.,116.),float2(104.,46.));
    q = rotateAt(q,float2(484.,268.),.074*lag*nearTip);
    q = rotateAt(q,float2(356.,121.),.05*lag*farTip);
    return q;
}

half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    float ridge = q.x+.19*q.y+.00073*(q.y-272.)*(q.y-272.);
    float x = ridge-lerp(28.,714.,smoothstep(.31,.891,t));
    float light = .45*exp2(-.00039*x*x)+.21*exp2(-.0039*x*x);
    float glaze = smoothstep(.13,.691,print.g)*pulse(t,.35,.591,.865);
    print += (1.-print)*half3(1.,.84,.58)*light*glaze;
    return tex2Dbias(_ClipMask,float4(uv,0.,.756)).a;
}
#endif

#if defined(PROFILE_TEAM_HORSE)
#define SPOTLIGHT_ENCORE 1
// CE1-SV-E1. A single step reaches the unfinished drawing late.
// Anchor all three divisions and keep the printed artist credit still.
float2 encorePoint(float2 p, float t)
{
    float rear = pulse(t,.036,.229,.426);
    float nearLeg = pulse(t,.241,.433,.628);
    float farLeg = pulse(t,.427,.604,.782);
    float swish = pulse(t,.089,.309,.565)-.45*pulse(t,.444,.702,.917);
    float2 q = p;
    if (p.x<127.)
    {
        float tail = smoothstep(0.,31.,p.x)*(1.-smoothstep(45.,90.,p.x))
                   * smoothstep(236.,389.,p.y)*(1.-smoothstep(418.,437.,p.y));
        q.x += 11.2*tail*swish;
        q.y += 6.2*tail*rear;
    }
    else if (p.x<275.)
    {
        float rump = oval(p,float2(192.,213.),float2(58.,62.));
        q.y -= 3.8*rear*rump;
        float heel = smoothstep(130.,147.,p.x)*(1.-smoothstep(168.,198.,p.x));
        q.x += 3.2*nearLeg*heel*smoothstep(313.,426.,p.y);
    }
    else if (p.x<437.)
    {
        float shins = smoothstep(301.,421.,p.y)*(1.-smoothstep(27.,58.,abs(p.x-335.)));
        float side = smoothstep(318.,351.,p.x);
        q.y += shins*(4.6*nearLeg+lerp(8.1*nearLeg,10.3*farLeg,side));
        q.x -= shins*(7.4*nearLeg-5.2*farLeg);
        q.y += 3.4*nearLeg*oval(p,float2(365.,207.),float2(74.,66.));
    }
    else
    {
        float nod = pulse(t,.297,.496,.666)-.62*pulse(t,.561,.727,.938);
        float head = smoothstep(445.,505.,p.x)*(1.-smoothstep(579.,600.,p.x))
                   * smoothstep(142.,166.,p.y)*(1.-smoothstep(333.,388.,p.y));
        q.y -= 5.8*nod*head;
        q = rotateAt(q,float2(512.,195.),-.063*nod*head);
        float snort = pulse(t,.559,.65,.754)+.7*pulse(t,.711,.809,.942);
        q.x -= .088*(q.x-556.)*snort*oval(q,float2(555.,318.),float2(44.,31.));
        float blink = pulse(t,.381,.455,.536);
        float eye = (1.-smoothstep(4.,12.,abs(q.x-519.)))*exp2(-.025*(q.y-213.)*(q.y-213.));
        q.y += 1.25*blink*(q.y-213.)*eye;
    }
    return q;
}

half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    // Exclude the extended margins above and below the original strip.
    float2 d = abs(p-float2(300.,295.))-float2(280.,135.);
    float edge = 20.-length(max(d,0.));
    return smoothstep(0.,1.56,edge);
}
#endif

#if defined(PROFILE_SANDALS)
#define SPOTLIGHT_ENCORE 1
// PN13. Six toe taps chase each other across the row. The pair of clogs
// answers with a second beat. Keep each buckle rigid across its own strap.
float2 encorePoint(float2 p,float t)
{
    float2 q = p+float2(-24.,44.);
    float x = q.x-.24*(q.y-342.)*smoothstep(349.,423.,q.x);
    float n = smoothstep(85.,138.,x)+smoothstep(170.,225.,x)
            + smoothstep(257.,320.,x)+smoothstep(338.,397.,x)+smoothstep(418.,477.,x);
    float s = t-.081*n;
    float up = pulse(s,.012,.186,.35);
    float hit = pulse(s,.287,.379,.49);
    float middle = smoothstep(179.,229.,x)*(1.-smoothstep(338.,399.,x));
    float again = middle*pulse(t,.593,.747,.923);
    float toes = smoothstep(250.,419.,q.y);
    q.y += (17.6*up-4.5*hit+14.5*again)*(.65+.35*toes);
    q.x -= (up+.84*again)*(1.+3.2*toes)*cos(3.14159265*n);
    return q;
}

half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    return tex2Dbias(_ClipMask,float4(uv,0.,.43)).a;
}
#endif
