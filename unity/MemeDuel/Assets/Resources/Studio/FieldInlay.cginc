// The relief is anchored to the full 17.89 x 9.85 metre playing surface.
// Both players meet at y = 0. _Drift supplies the only moving light source.
#ifndef MEMEDUEL_FIELD_INLAY
#define MEMEDUEL_FIELD_INLAY

// Sample only clean artwork. Keep a uniform scale over the globe and
// drum, with extra room above and below for the physical scenery.
float2 MDMatSample(float2 uv){
    float2 q=(uv-.5)*.91;
    float t=max(abs(q.y)-.35,0.);
    return .5+float2(clamp(q.x,-.33,.33),q.y-sign(q.y)*3.7*t*t);
}

// Finish the print in coloured glass before reaching the baked props.
// This keeps the map dots round all the way out to the mounting rails.
half3 MDGlass(half3 ink,float2 uv,float2 p,half theme){
    float side=smoothstep(.48,.72,p.x);
    float left=step(uv.x,.5);
    float2 led=float2((p.x-.96)*8.,(p.y-.57)*2.);
    half3 shade=lerp(half3(.023,.008,.062),half3(.004,.025,.057),left);
    half3 accent=lerp(half3(.080,.008,.064),half3(.006,.064,.085),left);
    if(theme>.5){
        shade=half3(.004,.018,.026);
        accent=half3(.059,.019,.005);
    }
    return lerp(ink,shade+accent*rcp(1.+dot(led,led)),side);
}

float MDGroove(float d,float radius,float aa){
    return saturate(.5+(radius-abs(d))/aa);
}
float MDPearl(float2 q,float radius,float aa){
    return MDGroove(length(q),radius,aa);
}
float MDGlint(float2 q){
    return rcp(1.+dot(q,q));
}
float MDStone(float2 index){
    float3 seed=frac(index.xyx*float3(.1031,.1030,.0973));
    seed+=dot(seed,seed.yzx+31.32);
    return frac((seed.x+seed.y)*seed.z);
}

// A faint centre seal reads as an engraving under the playing pieces.
// A fan of scalloped ribs, alternating gold and recessed jade, meets a pearl.
half3 MDShell(float2 p,float aa){
    float r=length(p);
    float inner=MDGroove(r-.913,.016,aa);
    float outer=MDGroove(r-.979,.009,aa);
    float2 v=float2(p.x,p.y+.443);
    float d=length(v);
    float u=abs(v.x)/max(d,.001);
    float rib=abs(frac(u*4.8+.5)-.5);
    float scallop=d+.31*u*u+.184*rib*rib-1.057;
    float wing=.49*abs(v.x)-v.y;
    float clipEdge=max(scallop,wing);
    float cavity=smoothstep(.115,.201,d)*(1.-smoothstep(-.015,.018,clipEdge));
    float spine=MDGroove(rib*d,.053,aa*4.);
    float gold=MDGroove(clipEdge,.017,aa)*smoothstep(.093,.139,d);
    gold+=MDGroove(d-.126,.016,aa);
    float pearl=MDPearl(v,.069,aa);
    float inlay=MDGroove(r-.785,.035,aa)*smoothstep(.19,.39,clipEdge);
    float shade=saturate((1.-.9*rib)*cavity);
    return half3(.017,.116,.091)*(shade+.52*inlay)
         + half3(.29,.169,.052)*(gold+.56*spine*cavity+.56*inner+.27*outer)
         + half3(.42,.45,.29)*pearl;
}

// Three refracted wave fronts. The narrowing gap between the two highest
// fronts forms a caustic without a texture atlas or a neighbourhood search.
float MDCaustic(float2 p,float2 drift){
    float3 v=float3(2.78*p.x,2.39*p.y-1.54*p.x,-2.43*p.y-1.29*p.x);
    float3 w=sin(v.yzx*.72+float3(drift.y,-drift.x,drift.x)*.43);
    float3 h=sin(v+w*1.34+.39*float3(drift.x,drift.y,-drift.y));
    float a=max(h.x,h.y);
    float gap=max(a,h.z)-max(min(h.x,h.y),min(a,h.z));
    float crest=saturate(1.-gap*3.6);
    return crest*crest*(.52+.39*w.z);
}

half3 MDLagoon(float2 p,float aa,float2 drift){
    float2 q=abs(p);
    float side=smoothstep(4.82,7.65,q.x);
    float caustic=MDCaustic(p,drift);
    // Diamond-cut jade tiles with an inset joint and a thin lit bevel.
    float2 tile=float2(p.x+p.y,p.x-p.y)*.61+.5;
    float2 edge=.5-abs(frac(tile)-.5);
    float seam=min(edge.x,edge.y);
    float stone=MDStone(floor(tile));
    float carved=MDGroove(seam,.011,aa);
    float bevel=MDGroove(seam-.021,.008,aa);
    float light=saturate(.30+.42*side+.07*drift.x+.21*stone);
    half3 c=lerp(half3(.003,.032,.050),half3(.004,.117,.137),light*light);
    c*=1.-(.24+.23*side)*carved;
    c+=half3(.006,.034,.031)*bevel*(.31+.64*side);
    c+=half3(.028,.145,.128)*caustic*(.12+.96*side);
    // Staggered scales along the stone border, fading towards the cards.
    UNITY_BRANCH if(q.x>5.44){
        float2 f=float2(q.y*1.38,(q.x-5.44)*2.76);
        float2 arc=float2(frac(f.x+.5*floor(f.y))-.5,.5*frac(f.y));
        float lower=length(float2(.5-abs(arc.x),arc.y+.5));
        float radius=lower<.707107?lower:length(arc);
        float stroke=MDGroove(abs(frac((.707107-radius)*7.+.5)-.5),.086,aa*9.66);
        c+=half3(.015,.041,.029)*stroke*side;
        c+=half3(.144,.077,.019)*MDGroove(abs(q.x-5.843)-.044,.012,aa);
    }
    float r=length(p);
    UNITY_BRANCH if(r<1.04){
        c*=1.-.35*(1.-smoothstep(.938,1.018,r));
        c+=.13*MDShell(p,aa);
    }
    return c;
}

// Four long rays and four short rays cut into a brass compass.
float MDCompass(float2 p,float aa){
    float2 a=abs(p);
    float2 b=abs(float2(p.x+p.y,p.x-p.y))*.707107;
    float rim=length(p);
    float longRay=dot(float2(min(a.x,a.y),max(a.x,a.y)),float2(1.,.218))-.176;
    float shortRay=dot(float2(min(b.x,b.y),max(b.x,b.y)),float2(1.,.249))-.143;
    float rose=min(longRay,shortRay);
    float ray=MDGroove(rose,.018,aa);
    float facet=step(rose,.0)*step(.0,p.x*p.y*(a.x-a.y))*.29;
    float ring=MDGroove(rim-.648,.011,aa)+.47*MDGroove(rim-.691,.007,aa);
    return ray+facet+.73*ring+.6*MDGroove(rim-.116,.021,aa);
}

// The coordinates are folded over the short axis for a matching engraved
// star atlas on each long edge. Only star intensity depends on the light.
half3 MDOrbit(float2 p,float aa,float2 drift){
    float2 q=abs(p);
    float side=smoothstep(4.66,7.82,q.x);
    float2 galaxy=float2(q.x*.29,p.y*.61);
    float dust=MDGlint(galaxy-float2(2.02,drift.x*.38));
    float2 bloom=float2(p.x*.18+drift.y*.29,(p.y-.34*p.x)*.78);
    float nebula=MDGlint(bloom)*MDGlint(float2(q.x*.12,0.));
    half3 c=half3(.014,.006,.052)+half3(.108,.014,.105)*dust;
    c+=half3(.010,.008,.041)*nebula;
    // Scattered pinlights, kept below the contrast of the slot outlines.
    float2 cells=float2(.845*p.x+.535*p.y,.845*p.y-.535*p.x)*2.61;
    float seed=MDStone(floor(cells));
    float2 local=frac(cells)-.5+.78*(frac(seed*float2(35.63,9.89))-.5);
    float star=MDGlint(local*(48.-25.*seed));
    float spark=.47+.16*drift.y*seed+.36*side;
    c+=half3(.27,.221,.39)*star*star*spark*(.14+.86*seed*seed);
    // Nested inclined tracks. Rescale distance for the compressed ellipse.
    float2 k=float2(.952*p.x+.305*p.y,-.305*p.x+.952*p.y);
    float route=length(k*float2(.51,1.));
    float orbit=MDGroove(abs(route-3.68)-.047,.009,aa);
    // Four small suns sit on the same inclined orbit. Their
    // off-axis glint picks up the drift but never changes the path.
    float2 planet=abs(k)-float2(4.21,2.989);
    float rim=MDGroove(length(planet)-.118,.016,aa);
    c+=half3(.153,.092,.047)*(rim+.51*MDGlint((planet-.047*drift)*14.));
    orbit+=.74*MDGroove(length(p*float2(.94,1.05))-3.543,.009,aa);
    float r=length(p);
    float copper=MDGroove(r-.946,.015,aa)+.4*MDGroove(r-1.01,.008,aa);
    UNITY_BRANCH if(r<.9)copper+=MDCompass(p,aa);
    c+=half3(.096,.048,.035)*copper+half3(.081,.051,.136)*orbit*(.23+.58*side);
    UNITY_BRANCH if(q.x>4.82){
        // Brass constellation. Interpolate neighbouring knots on one strip
        // so linked strokes meet exactly without a segment loop.
        float2 v=float2((q.x-6.313)*1.133,(q.y-.50)*1.25);
        float knot=floor(v.y);
        float a=MDStone(float2(knot,8.11));
        float b=MDStone(float2(knot+1.,8.11));
        float x=lerp(a,b,frac(v.y))*2.09;
        float stroke=MDGroove((v.x-x)*rsqrt(1.+4.37*(a-b)*(a-b)),.012,aa*1.19);
        float2 node=abs(float2(v.x-2.09*(frac(v.y)<.5?a:b),frac(v.y+.5)-.5));
        float circle=length(node);
        float flare=MDGroove(min(node.x,node.y)+.21*max(node.x,node.y),.033,aa);
        float atlas=(1.-smoothstep(.18,.46,circle))*step(abs(v.y-2.),2.48);
        float segment=1.-smoothstep(2.,2.025,abs(v.y-2.));
        c+=half3(.34,.163,.051)*(.46*stroke*segment+atlas*(flare+.45*MDGroove(circle-.104,.013,aa)));
        c+=half3(.42,.36,.29)*atlas*MDGlint(node*15.);
        c+=half3(.095,.046,.051)*MDGroove(abs(q.x-5.833)-.04,.011,aa);
    }
    return c;
}
#endif
