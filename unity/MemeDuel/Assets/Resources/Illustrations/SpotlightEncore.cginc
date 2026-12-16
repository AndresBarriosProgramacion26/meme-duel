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

#if defined(PROFILE_HUH)
#define SPOTLIGHT_ENCORE 1
// MM-01. Catch the sound with one ear, snap up, then shape the short vowel.
// Reframe the small cat on the left of the photograph without stretching it.
float2 encorePoint(float2 px, float t)
{
    float2 p = float2(151.,251.)+(px-300.)*.845;
    float hear = pulse(t,.008,.114,.244);
    float start = pulse(t,.102,.292,.572);
    float listen = smoothstep(.199,.378,t)*(1.-smoothstep(.69,.966,t));
    float answer = pulse(t,.222,.365,.579);
    float second = pulse(t,.502,.656,.898);
    float2 q = p;
    float neck = 1.-smoothstep(188.,355.,p.y);
    q.y += neck*(11.8*start+3.3*listen-3.1*hear-2.9*second);
    q = rotateAt(q,float2(162.,217.),neck*(.03*hear-.095*listen+.048*second));
    q.x -= .029*(q.x-156.)*start*pulse(q.y,188.,278.,384.);

    float twitch = pulse(t,.061,.163,.293)-.37*pulse(t,.272,.354,.47);
    q = rotateAt(q,float2(96.,119.),-.147*hear*oval(q,float2(71.,67.),float2(56.,62.)));
    q = rotateAt(q,float2(197.,96.),.137*twitch*oval(q,float2(223.,46.),float2(48.,63.)));
    float2 eye = q.x < 166. ? float2(134.,158.) : float2(198.,147.);
    float gaze = oval(q,eye,float2(28.,28.));
    q -= gaze*((q-eye)*(.121*start+.036*listen)+float2(1.4*listen-1.9*second,-.8*start));
    float jaw = oval(q,float2(179.,225.),float2(42.,31.));
    q.y -= jaw*(q.y-215.)*(.326*answer-.149*hear-.143*second);
    return q;
}
half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    // The off-frame flank fades out before UV clamping can leave a stripe.
    float dy = max(abs(q.y-305.)-12.,0.);
    float edge = q.x-.00195*dy*dy*(1.-smoothstep(0.,44.,q.x));
    return tex2Dbias(_ClipMask,float4(uv,0.,.91)).a*smoothstep(0.,12.,edge);
}
#endif

#if defined(PROFILE_POLITE)
#define SPOTLIGHT_ENCORE 1
// MM-05. Lift the tips of the real smile, squint, then make a small courteous bow.
float2 encorePoint(float2 p, float t)
{
    float smile = smoothstep(.042,.283,t)*(1.-smoothstep(.653,.947,t));
    float bow = pulse(t,.223,.432,.705);
    float up = pulse(t,.04,.196,.374)+.73*pulse(t,.58,.754,.967);
    float squint = pulse(t,.248,.441,.631);
    float twitch = pulse(t,.604,.713,.845)-.43*pulse(t,.796,.866,.968);
    float head = (1.-smoothstep(349.,554.,p.y))*(1.-smoothstep(457.,559.,p.x));
    float2 q = p-head*float2(3.1*bow-1.9*up,15.4*bow-4.1*up);
    q = rotateAt(q,float2(301.,353.),head*(.041*up-.027*bow));
    q = rotateAt(q,float2(454.,179.),.114*twitch*oval(q,float2(492.,78.),float2(77.,103.)));

    float2 eye = q.x < 308. ? float2(230.,224.) : float2(387.,237.);
    float2 d = q-eye;
    float dy = d.y-.081*d.x;
    float lid = (1.-smoothstep(26.,60.,abs(d.x)))*exp2(-.00107*dy*dy);
    q.y += dy*lid*(.58*squint+.114*smile);
    float left = oval(q,float2(211.,329.),float2(72.,45.));
    float right = oval(q,float2(375.,350.),float2(70.,44.));
    q.y += (6.9*left+8.1*right)*smile;
    q.x += (left-right)*4.4*smile;
    return q;
}
half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    float edge = 276.-length(float2(q.x-299.,.958*max(q.y-293.,0.)));
    return tex2Dbias(_ClipMask,float4(uv,0.,1.04)).a*smoothstep(0.,68.,edge);
}
#endif

#if defined(PROFILE_PANDA)
#define SPOTLIGHT_ENCORE 1
// DD23. One last effort, then the three hanging silhouettes go limp in sequence.
// The rail never bends. Leave space around the white lettering below the paws.
float2 encorePoint(float2 p, float t)
{
    float rise = pulse(t,.016,.181,.361);
    float sag = pulse(t,.194,.408,.728)+.42*pulse(t,.647,.796,.992);
    float left = pulse(t,.133,.337,.561)-.64*pulse(t,.517,.717,.943);
    float mid = pulse(t,.218,.414,.638)-.58*pulse(t,.585,.784,.984);
    float kick = pulse(t,.047,.247,.476)-.18*pulse(t,.406,.57,.727)+.33*pulse(t,.666,.813,.987);
    float back = 1.-smoothstep(137.,249.,p.y);
    float2 q = p;
    q.y += back*(7.2*rise-10.8*sag);
    q.x += back*(p.x-297.)*(.027*rise-.048*sag);

    float loose = smoothstep(348.,479.,p.y);
    float a = 1.-smoothstep(207.,267.,p.x);
    float c = smoothstep(307.,379.,p.x);
    float b = 1.-a-c;
    q.x += loose*(10.8*left*a-8.8*mid*b-16.*kick*c);
    q.y += loose*((5.6*rise-1.6*sag)*a+(6.2*mid+2.8*sag)*b+(12.9*kick-4.8*sag)*c);
    return q;
}
half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    half animal = tex2Dbias(_ClipMask,float4(uv,0.,1.68)).a*smoothstep(0.,32.,min(q.x,600.-q.x));
    float2 inkUV = float2(p.x,600.-p.y)/600.;
    half3 ink = tex2D(_MainTex,inkUV).rgb;
    if (p.x>194. && p.x<355. && p.y>511. && p.y<591.)
    {
        half3 edge = tex2Dlod(_MainTex,float4(inkUV,0.,2.59)).rgb;
        #ifndef UNITY_COLORSPACE_GAMMA
            ink = LinearToGammaSpace(ink);
            edge = LinearToGammaSpace(edge);
        #endif
        half letter = smoothstep(.515,.935,min(ink.r,min(ink.g,ink.b)));
        half border = smoothstep(.485,.658,min(edge.r,min(edge.g,edge.b)));
        half alpha = max(letter,.986*border);
        if (alpha>animal) print = ink;
        animal = max(animal,alpha);
    }
    return animal;
}
#endif

#if defined(PROFILE_SWOLE)
#define SPOTLIGHT_ENCORE 1
// Q15. Lead with alternating shoulders. Ease the chest out over the planted feet.
float2 encorePoint(float2 p, float t)
{
    float sink = pulse(t,.016,.136,.285);
    float show = smoothstep(.14,.451,t)*(1.-smoothstep(.694,.973,t));
    float a = pulse(t,.093,.255,.493)+.55*show;
    float b = pulse(t,.239,.405,.624)+.55*show;
    float chin = pulse(t,.405,.594,.907);
    float shoulders = 1.-smoothstep(278.,456.,p.y);
    float2 q = p;
    q.y += shoulders*(9.3*show-6.2*sink);
    q.x -= (q.x-308.)*pulse(q.y,125.,238.,397.)*(.043*show-.021*sink);
    float lower = smoothstep(369.,466.,q.y);
    float left = 1.-smoothstep(181.+14.*lower,255.-14.*lower,q.x);
    float right = smoothstep(371.+16.*lower,439.-15.*lower,q.x);
    float pump = left*a+right*b;
    q.y += 8.2*pump*pulse(q.y,110.,215.,364.);
    q.x += (left*a-right*b)*pulse(q.y,173.,275.,421.)*6.7;
    float forearm = smoothstep(295.,423.,q.y);
    q.x -= forearm*(left*a-right*b)*5.1;
    q.y += forearm*9.2*pump;
    float head = 1.-smoothstep(119.,191.,q.y);
    q = rotateAt(q,float2(331.,138.),head*(.064*chin-.023*sink));
    q.y += head*(4.7*chin-1.7*sink);
    q = rotateAt(q,float2(322.,72.),-.16*chin*oval(q,float2(311.,51.),float2(25.,24.)));
    return q;
}
half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    half mask = tex2Dbias(_ClipMask,float4(uv,0.,.32)).a;
    // Drop the dark blue fringe of the original matte without keying the eyes.
    half body = tex2Dbias(_ClipMask,float4(uv,0.,1.76)).a;
    return mask*max(smoothstep(.49,.94,body),smoothstep(.132,.566,print.r));
}
#endif

#if defined(PROFILE_BONK)
#define SPOTLIGHT_ENCORE 1
// Q16. The grip is the pivot. The ears dip on contact and rebound a beat later.
float2 encorePoint(float2 p, float t)
{
    float prep = pulse(t,.043,.279,.403);
    float tap = pulse(t,.282,.421,.561);
    float recoil = pulse(t,.441,.609,.891);
    float duck = pulse(t,.319,.463,.699)-.228*pulse(t,.605,.744,.961);
    float2 pivot = float2(280.,455.);
    float along = dot(p-pivot,float2(.679,-.734));
    float side = dot(p-pivot,float2(.734,.679));
    float shaft = smoothstep(-74.,-10.,side)*(1.-smoothstep(19.,91.,side))*smoothstep(0.,67.,along);
    float2 q = rotateAt(p,pivot,shaft*(.019*prep-.047*tap+.012*recoil));

    float sitter = 1.-smoothstep(259.,323.,p.x);
    float look = sitter*(1.-smoothstep(264.,369.,p.y));
    q = rotateAt(q,float2(162.,290.),look*(.043*prep-.049*tap+.014*recoil));
    float paw = oval(q,float2(270.,447.),float2(84.,64.));
    q.y += paw*(3.5*prep-2.2*tap+1.2*recoil);
    float bow = smoothstep(306.,369.,p.x)*(1.-smoothstep(371.,490.,p.y))*(1.-shaft);
    q.y -= 12.6*duck*bow;
    q.x -= 4.8*duck*bow;
    return q;
}
half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    half mask = tex2Dbias(_ClipMask,float4(uv,0.,.76)).a;
    // Remove the soft white fringe only at the cut edge, sparing pale fur.
    half body = tex2Dbias(_ClipMask,float4(uv,0.,1.94)).a;
    half edge = 1.-smoothstep(.32,.89,body);
    half veil = min(print.r,min(print.g,print.b));
    mask *= 1.-edge*smoothstep(.37,.874,veil);
    print = saturate((print-.49*edge*veil)/(1.-.49*edge*veil));
    // Read BONK at its fixed position. Keep a rim of the original white paper,
    // so the black lettering remains legible on a dark or moving background.
    float2 delta = p-float2(280.,455.);
    float along = dot(delta,float2(.679,-.734));
    float side = dot(delta,float2(.734,.679));
    float2 inkUV = float2(p.x,600.-p.y)/600.;
    half3 ink = tex2D(_MainTex,inkUV).rgb;
    half nearby = tex2Dlod(_MainTex,float4(inkUV,0.,2.66)).r;
    #ifndef UNITY_COLORSPACE_GAMMA
        ink = LinearToGammaSpace(ink);
        nearby = LinearToGammaSpace(nearby.xxx).r;
    #endif
    if (along>119. && along<291. && side > -72. && side < -22.)
    {
        print = ink;
        mask = 1.-min(smoothstep(.53,.74,ink.r),smoothstep(.815,.948,nearby));
    }
    // Both dogs end at the edge of their own original cutouts.
    float hem = p.x < 342. ? 505. : 495.;
    return mask*smoothstep(0.,17.,hem-q.y);
}
#endif

#if defined(PROFILE_CROCODILO)
#define SPOTLIGHT_ENCORE 1
// BR-02. Preserve the panoramic strip, including the cropped blades and sky.
// Open the existing gap between the teeth. The hinge stays near the cheek.
float2 encorePoint(float2 p, float t)
{
    float wide = pulse(t,.019,.229,.402)+.64*pulse(t,.407,.584,.738);
    float snap = pulse(t,.277,.409,.543)+.67*pulse(t,.633,.746,.933);
    float narrow = pulse(t,.262,.374,.491)+.63*pulse(t,.633,.724,.842);
    float travel = wide-.4*snap;
    float2 q = p;
    // Stretch mostly sky. The large upper tooth at x=158 sits on the hinge.
    float mouth = (1.-smoothstep(35.,167.,p.x))*smoothstep(147.,204.,p.y)
                  *(1.-smoothstep(326.,393.,p.y));
    float motion = mouth*travel;
    float jaw = smoothstep(266.-4.2*motion,293.+11.6*motion,p.y);
    q.y += motion*lerp(4.2,-11.6,jaw);
    float2 eye = q-float2(266.,184.);
    q.y += narrow*.58*(eye.y-.056*eye.x)*exp2(-.0053*eye.y*eye.y)
           *(1.-smoothstep(19.,38.,abs(eye.x)));

    float turn = smoothstep(.01,.418,t)*(1.-smoothstep(.531,.992,t));
    float2 hub = p.x>300. ? float2(522.,217.) : float2(47.,405.);
    float rotor = 1.-smoothstep(65.,139.,length(p-hub));
    float spin = rotor*(.119*turn+.041*wide-.032*snap);
    // Let each blade keep moving parallel to the cropped edge of the photo.
    q.x += (hub.y-p.y)*spin*smoothstep(0.,31.,min(p.x-7.,599.-p.x));
    q.y += (p.x-hub.x)*spin*smoothstep(0.,43.,min(p.y-140.,460.-p.y));
    return q;
}
half encoreAlpha(float2 p,float2 q,float2 uv,float t,inout half3 print)
{
    float2 d = abs(p-float2(303.,300.))-float2(271.,135.);
    float edge = 25.-length(max(d,0.));
    return smoothstep(0.,4.,edge);
}
#endif
