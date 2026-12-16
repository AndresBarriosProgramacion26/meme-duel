// The print, the foil dies and the moving light live in different spaces.
// A fixed facet at a fixed UV reacts to a half-vector. Nothing scrolls.
#ifndef MEMEDUEL_SURFACE_CGINC
#define MEMEDUEL_SURFACE_CGINC
sampler2D _Subject;
float _HasSubject,_Relief;

float3 MDFacet(float2 cell){
    float3 v=frac(cell.xyx*float3(.1031,.1030,.0973));
    v+=dot(v,v.yxz+31.32);
    return frac((v.xxy+v.yzz)*v.zyx);
}
float MDDistance(float2 uv){
    float2 q=max(abs(uv-.5)*2.-float2(.897,.936),0.)*float2(1.,1.60909);
    return (.103-length(q))*.5;
}
half3 MDScreen(half3 ink){
    #ifndef UNITY_COLORSPACE_GAMMA
        return GammaToLinearSpace(ink);
    #else
        return ink;
    #endif
}
half3 MDInk(half3 c){
    #ifndef UNITY_COLORSPACE_GAMMA
        return LinearToGammaSpace(c);
    #else
        return c;
    #endif
}
float MDFlash(float3 seed,float2 light,float t){
    float focus=dot(light,seed.yz*2.-1.)*3.;
    float wave=.5+.5*cos(6.283*seed.x+t*(.78+seed.y*.85)+focus);
    return smoothstep(.63,.998,wave);
}
float MDStar(float2 st,float size,float2 light,float t,float rate){
    float2 uv=st*size;
    float3 key=MDFacet(floor(uv));
    float2 q=frac(uv)-.5+(key.yz-.5)*.48;
    float shine=MDFlash(key,light,t);
    float2 a=abs(q)/(.42+.67*shine);
    float r=length(a);
    float core=1.-smoothstep(.009,.053,r);
    float fade=1.-smoothstep(.0,.21,r);
    float spikes=(1.-smoothstep(.0,.012+r*.013,min(a.x,a.y)))*(1.-smoothstep(.01,.244,r));
    return saturate(core+.31*fade*fade+spikes)*shine*step(key.y,rate);
}
float MDFlakes(float2 st,float scale,float2 light,float t){
    float2 cell=st*scale;
    float3 seed=MDFacet(floor(cell));
    float2 p=frac(cell)-.5+(seed.zy-.5)*.57;
    float energy=MDFlash(seed,light,t);
    float dotSize=.08+seed.z*.19;
    return (1.-smoothstep(dotSize*.18,dotSize,length(p)))*energy;
}
// One cyclic hue around the silhouette. Using the polar coordinate of the
// normalised rectangle keeps the colour continuous across all four corners.
half3 MDHalo(float2 uv,float offset){
    float2 v=uv-.5;
    float hue=.115+atan2(v.x,v.y)*.159154943+offset;
    float3 rgb=saturate(abs(frac(hue+float3(0.,.6666667,.3333333))*6.-3.)-1.);
    rgb=rgb*rgb*(3.-2.*rgb);
    return .255+.745*rgb;
}
// The colour substrate and the specular flecks use separate masks.
half4 MDTrim(float2 uv,float d,float grade){
    float aa=clamp(fwidth(d)*.52,.00076,.003);
    if(d<-.004 || d>.037 || grade<.5)return 0;
    float coverage=smoothstep(.003-aa,.003+aa,d)*(1.-smoothstep(.031-aa,.031+aa,d));
    float bevel=smoothstep(.005,.009,d)*(1.-smoothstep(.025,.029,d));
    float polished=.5+.5*cos((uv.x+uv.y*1.61)*7.1);
    half3 body=grade<1.5?lerp(half3(.095,.29,.76),half3(.50,.82,.99),polished):
        MDHalo(uv,0.)*(.87+.13*polished);
    half3 bevelInk=grade<1.5?half3(.83,.96,1.):lerp(MDHalo(uv,0.),half3(1.,1.,1.),.69);
    float inner=smoothstep(.028,.031,d);
    half3 ink=lerp(bevelInk,body,bevel)*(1.-inner*.53);
    if(grade<1.5){
        float hatch=abs(frac((uv.x+uv.y*1.61)*66.)-.5);
        ink=lerp(ink,bevelInk,.25*bevel*(1.-smoothstep(.0,.105,hatch)));
    }
    return half4(MDScreen(ink),coverage);
}
// Return a straight-alpha coating. ink is sampled from the actual print so that
// metallic type follows the glyphs, even on two-groove names and narrow digits.
half4 MDSurface(float2 uv,float d,float4 optics,float detail,half3 source){
    float grade=optics.x,t=optics.w;
    if(grade<.5||d<.003)return 0;
    float2 st=float2(uv.x,(1.-uv.y)*1.60909);
    float2 angle=optics.yz;
    float2 light=float2(.38*cos(t*.83)+.12*sin(t*.43),.30*sin(t*.74)) + angle*1.35;
    float tilt=saturate(length(angle));
    float bright=.5+.5*cos(5.2*st.x-3.*st.y+light.x*4.+light.y*2.);
    float2 art=(st-float2(.04545455,.18484848))*1.1;
    half3 cold=half3(.77,.935,1.);
    half3 sun=half3(1.,.794,.20);
    half3 tint=0;
    float alpha=0;
    // Clear glitter over the continuous spectrum, independent of the name foil.
    if(d<.032 && grade<1.5){
        // A narrow pearly channel with paired corner cuts only on Rare.
        float rail=smoothstep(.004,.008,d)*(1.-smoothstep(.024,.029,d));
        float2 edges=min(uv,1.-uv)*float2(1.,1.60909);
        float corner=1.-smoothstep(.085,.168,max(edges.x,edges.y));
        float notch=1.-smoothstep(.002,.005,abs(frac((edges.x+edges.y)*39.)-.5)*.023);
        float lip=smoothstep(.012,.014,d)*(1.-smoothstep(.019,.021,d));
        tint=lerp(half3(.45,.925,.78),half3(.90,1.,.97),bright);
        tint=lerp(tint,half3(.08,.42,.37),saturate(lip*.8+corner*notch*.7));
        alpha=rail*.99;
    }else if(d<.032 && grade>1.5){
        float rail=smoothstep(.003,.007,d)*(1.-smoothstep(.027,.032,d));
        if(grade>2.5){
            float2 cell=st*169.;
            float3 chip=MDFacet(floor(cell));
            float2 q=frac(cell)-.5+(chip.yz-.5)*.48;
            float fleck=1.-smoothstep(.028,.31,abs(q.x)+abs(q.y)*.87);
            float energy=MDFlash(chip,light,t)*fleck;
            float grain=MDFlakes(st,103.,light*1.15,t)+.56*MDFlakes(st.yx,256.,light.yx,t*.94);
            float glints=MDStar(st,17.,light,t,.98)+MDStar(st,28.,light,t*.86,.64);
            float hueOffset=.054*light.x-.032*light.y;
            half3 film=MDHalo(uv,hueOffset);
            float chipLight=saturate(.055+energy*1.73+grain+.11*bright);
            tint=lerp(film*(.78+.286*chip.x),half3(1.,.99,1.),chipLight);
            tint=lerp(tint,half3(1.,1.,1.),saturate(grain*1.55+glints*2.5));
            alpha=rail*saturate(.62+.12*chip.x+energy*.79+grain*.92+glints*2.);
        }else{
            tint=cold;
            alpha=rail*(.038+.30*bright);
        }
    }else if(st.y>.041&&st.y<.17&&st.x>.051&&st.x<.797){
        // Rare is a silver name. Super Rare adds a quiet platinum engraving.
        // The enamel behind the title stays dark, down to the letter counters.
        half3 ink=MDInk(source);
        float mask=smoothstep(.42,.92,min(ink.r,ink.g));
        float emboss=.5+.5*cos(st.y*84.+st.x*8.+dot(light,float2(4.1,3.2)));
        float shine=saturate(emboss*.60+bright*.56);
        tint=lerp(half3(.46,.765,.744),half3(.97,1.,1.),shine);
        if(grade>1.5)tint=lerp(half3(.49,.78,.985),half3(.99,1.,1.),shine);
        if(grade>2.5){
            float twinkle=MDStar(st,10.,light,t,1.)+MDFlakes(st,101.,light,t);
            tint=lerp(half3(1.,.64,.076),half3(1.,.978,.605),shine);
            tint=lerp(tint,half3(1.,1.,.91),saturate(twinkle*2.+smoothstep(.84,1.,shine)*.4));
        }
        alpha=mask;
    }else if(grade>2.5&&st.y>.040&&st.y<.174&&st.x>.791&&st.x<.958){
        // Gold medallion and polished blue-black engraving. Preserve the
        // original icon, level, rank or Link value rather than drawing a star.
        half3 ink=MDInk(source);
        float2 q=(st-float2(.878,.108))*float2(11.85,15.84);
        float qedge=max(max(abs(q.x),abs(q.y)),abs(q.x+q.y)*.59);
        float medallion=1.-smoothstep(.943,.985,qedge);
        float engrave=1.-smoothstep(.14,.67,max(ink.r,max(ink.g,ink.b)));
        float facets=.5+.5*cos(atan2(q.y,q.x)*12.+light.x*4.);
        float pulse=saturate(.18+.47*bright+.24*facets+.5*MDStar(st,9.,light,t,1.));
        tint=lerp(half3(.94,.50,.055),half3(1.,.98,.645),pulse);
        tint=lerp(tint,lerp(half3(.032,.037,.133),half3(.48,.17,.01),bright),engrave);
        alpha=medallion*.94;
    }else if(grade>1.5&&all(art>0.)&&all(art<1.)&&_HasSubject>.5){
        float2 key=float2(art.x,1.-art.y);
        float subject=tex2D(_Subject,key).a;
        float border=1.-smoothstep(.484,.5,max(abs(art.x-.5),abs(art.y-.5)));
        float2 local=art-float2(.5,.407);
        float face=smoothstep(.085,.206,length((art-float2(.50,.232))*float2(.61,1.4)));
        float spark=MDStar(art,10.,light,t,.36)+MDStar(art,17.,light,t*.89,.16);
        float grain=MDFlakes(art,122.,light,t);
        float2 origin=art-float2(-.11,-.205);
        // Fine diffraction grooves on the SR background.
        float ring=length(origin)+.01*cos(art.x*13.-art.y*5.);
        float thread=abs(frac(ring*44.)-.5);
        float groove=detail*(1.-smoothstep(.0,.131,thread));
        float wave=.5+.5*cos(9.*art.x+6.*art.y+light.x*3.-light.y*4.);
        half3 back=lerp(half3(.165,.556,.971),half3(.87,1.,1.),wave);
        float lacquer=.065+.134*bright+.168*groove*(.46+.54*wave)+.25*grain+.91*spark;
        half3 front=cold;
        float satin=.011+.036*wave*face;
        if(grade>2.5){
            // An oblique, tessellated engraving refracts colour BEHIND the
            // illustration. The subject has its own clear finish and edge die.
            float2 grid=mul(float2x2(.866,.5,-.5,.866),art)*13.6;
            grid+=.21*sin(grid.yx*1.13)+.22*sin(grid.xy*2.41);
            float2 idx=floor(grid);
            float corner=step(frac(grid.x),frac(grid.y));
            float3 chip=MDFacet(idx+float2(4.9,7.1)*corner);
            float cut=MDFlash(chip,light*.9,t*.30);
            float hue=6.283*(.61*art.x-.70*art.y+dot(light,float2(.36,.285)));
            half3 spectrum=.59+.41*cos(hue+float3(0.,2.0944,4.1888)+(chip.x-.5)*1.31);
            back=lerp(spectrum,sun,.11+.12*bright);
            float etch=.5+.5*cos(atan2(local.y,local.x)*32.+length(local)*8.);
            lacquer=.105+.112*bright+.218*cut+.065*etch*etch+.32*grain+spark;
        }
        // Pressed varnish on the subject. A soft shadow is displaced onto
        // the background, while the light on the raised side is driven by
        // the outward normal of the actual silhouette, not a rectangular rim.
        float premium=step(2.5,grade);
        float2 lamp=normalize(float2(-.57,.83)+light*.68+float2(.0001,0.));
        float2 v=float2(.0037,0.);
        float2 slope=float2(tex2D(_Subject,key-v).a-tex2D(_Subject,key+v).a,
                            tex2D(_Subject,key-v.yx).a-tex2D(_Subject,key+v.yx).a);
        float ridge=saturate(length(slope)*1.12);
        float sunward=saturate(dot(slope,lamp));
        float lip=pow(sunward,1.25)*.60+ridge*.15;
        float2 offset=lamp*(.011+.009*premium+.003*tilt);
        float contact=tex2Dlod(_Subject,float4(key+offset*.34,0.,1.12)).a;
        float soft=tex2Dlod(_Subject,float4(key+offset,0.,2.48)).a;
        float shadow=saturate(.24*contact+.37*soft)*(.48+.52*premium)*(1.-subject);
        // Two broad lights on the body and the shoulder. Fine changes follow
        // the underlying highlights. Preserve dark ink, eyes and facial detail.
        float value=dot(MDInk(source),half3(.25,.64,.11));
        float2 shoulder=(art-float2(.39+.19*light.x,.483+.154*light.y))*float2(3.7,4.3);
        float2 body=(art-float2(.653-.13*light.x,.724-.108*light.y))*float2(4.4,4.95);
        float coatLight=pow(saturate(1.-dot(shoulder,shoulder)),1.7);
        float fill=pow(saturate(1.-dot(body,body)),1.4);
        float sculpt=smoothstep(.17,.81,value);
        float glint=MDFlakes(art,64.,-light,t*.78)*(.27+.73*sculpt);
        float fire=MDStar(art,9.8,-light,t*.83,.53)+MDStar(art,15.2,light.yx,t*.63,.18);
        float fine=fire*(.25+.75*premium)*(.31+.69*smoothstep(.22,.55,value));
        float textureLight=.5+.5*cos(11.*value+dot(light,float2(3.6,-2.3))+t*.27);
        float silk=(.025+.145*coatLight+.127*fill)*(.27+.73*sculpt);
        silk+=.048*sculpt*textureLight*textureLight;
        float pearl=saturate(.19+.74*fill+.12*cos(4.8*art.x+light.x*4.2));
        half3 warm=lerp(half3(1.,.819,.454),half3(.684,.911,1.),pearl);
        front=lerp(cold,warm,premium);
        front=lerp(front,half3(1.,.999,.967),saturate(sunward+fine+glint+.12*coatLight));
        satin=(.48+.52*premium)*((silk+.35*glint+.95*fine)*(.037+.963*face)+lip*.82);
        subject=max(subject,ridge*.9);
        shadow*=_Relief;
        satin*=_Relief;
        back=lerp(back,half3(1.,1.,.98),saturate(spark*2.4+grain*.45));
        float coat=saturate(lacquer*(1.+.38*tilt))*(1.-subject);
        float top=saturate(satin*(1.+.41*tilt))*subject;
        float cover=(coat+top)*(1.-shadow)+shadow;
        half3 under=half3(.035,.034,.108);
        tint=((back*coat+front*top)*(1.-shadow)+under*shadow)/max(.0001,cover);
        alpha=cover*border;
    }
    return half4(MDScreen(tint),saturate(alpha));
}
#endif