using System;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using Object=UnityEngine.Object;

namespace MemeDuel
{
    // A summon is a 2D composition in points, with the table held at its natural angle.
    // At the last frame the actual zone takes over. Animation cannot modify a single move.
    internal sealed partial class DuelStage
    {
        static readonly string[] compass={"right","bottomRight","bottom","bottomLeft","left","topLeft","top","topRight"};
        static readonly Color[] signalColors={C(0xff3652),C(0x2c70ff),C(0xb275ff),C(0xffcc6e),Mint,Sky,Rose};
        static readonly Color[] summonColors={C(0x568aff),Mint,C(0xffbc28),C(0x449eff),C(0x4b72ff),Rose,Sun};
        static readonly Vector2 origin=new Vector2(800,390);
        const float Tau=2*Mathf.PI;
        RenderTexture paper;
        Material printSignal;
        partial void ShowPortrait(Rect bounds,float u,float opacity,ref bool shown);
        partial void ClearPortrait();
        public bool PortraitOnScreen{get;private set;}
        public void DisposeView()
        {
            FreePropShadow();
            for(int i=0;i<mateMeshes.Length;i++)if(!baked[i]&&mateMeshes[i]!=null)
                foreach(var mesh in mateMeshes[i])Object.Destroy(mesh);
            prints.ReleaseFinishes();
            if(printSignal)Object.Destroy(printSignal);
            if(hitInk)Object.Destroy(hitInk);
            if(paper){paper.Release();Object.Destroy(paper);}
            CloseSeal();
            DisposeSurface();
            ClearPortrait();
        }
        static Vector2 Rot2(float angle)=>new Vector2(Cos(angle),Sin(angle));
        static void Stroke(Vector2 a,Vector2 b,Color color,float w)=>Line(a.x,a.y,b.x,b.y,color,w);
        static Rect Central(Vector2 center,float width,float height)=>R(center.x-width*.5f,center.y-height*.5f,width,height);
        void Signal(float t,Vector2 center,float amount,bool pulse=false)
        {
            if(amount<=0)return;
            if(!printSignal){
                var shader=Resources.Load<Shader>("Studio/Signal");
                if(!shader||!shader.isSupported){
                    if(!pulse)Box(R(0,0,1600,900),Alpha(Ink,amount));
                    return;
                }
                printSignal=new Material(shader);
            }
            int route=Mathf.Clamp(Channel,0,6);
            printSignal.SetFloat("_Clock",t);
            printSignal.SetFloat("_Mode",route);
            var plate=pulse?Bounds(destination):default;
            printSignal.SetVector("_Center",new Vector4(center.x/1600,1-center.y/900,plate.width/900,plate.height/900));
            printSignal.SetVector("_Ink",pulse?hue:summonColors[route]);
            printSignal.SetVector("_Accent",signalColors[route]);
            printSignal.SetFloat("_Pulse",pulse?1:0);
            printSignal.SetFloat("_Weight",force);
            Composite(printSignal,amount);
        }
        void Composite(Material material,float amount)
        {
            if(!paper){
                int h=SystemInfo.graphicsMemorySize>0&&SystemInfo.graphicsMemorySize<1536?540:900;
                paper=new RenderTexture(h*16/9,h,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
                    {name="Meme Duel • 2D",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            }
            var target=RenderTexture.active;
            var srgb=GL.sRGBWrite;
            try{
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(Texture2D.whiteTexture,paper,material);
            }finally{RenderTexture.active=target;GL.sRGBWrite=srgb;}
            Picture(R(0,0,1600,900),paper,Alpha(Color.white,amount));
        }

        // All card faces come from the persistent library and keep the same printed aspect.
        static Rect FaceRect(Vector2 pos,float height)=>Central(pos,height*Prints.FaceW/Prints.FaceH,height);
        void FlatPrint(int id,Rect rect,float rotation,float alpha,Color edge,float aura=0,float reveal=-1)
        {
            if(rect.width<.01f||alpha<=.001f)return;
            var old=GUI.matrix;
            G.Rotate(rotation,rect.center);
            float r=rect.height*.027f;
            Box(R(rect.x-rect.width*.021f,rect.y+rect.height*.022f,rect.width*1.05f,rect.height*1.013f),
                C(0x01051d,.83f*alpha),r+2);
            if(aura>0){
                float turn=Mathf.Min(1,rect.width*.007f);
                Box(Inset(rect,-17*turn),Alpha(edge,aura*.1f*alpha),r+13);
                Box(Inset(rect,-8*turn),Alpha(edge,aura*.29f*alpha),r+7);
                Box(Inset(rect,-3*turn),Alpha(Color.Lerp(edge,Color.white,.73f),aura*alpha),r+2);
            }
            prints.DrawFace(rect,id,r,alpha);
            JewelBeat(id,rect,reveal,alpha);
            GUI.matrix=old;
        }
        // One short beat beyond the corners. The centre stays clear even on a small card.
        void JewelBeat(int id,Rect rect,float progress,float opacity)
        {
            if(reduced||progress<=0||progress>=1||rect.width<50||opacity<.01f)return;
            int grade=prints.Finish(id);
            if(grade==0)return;
            float unit=Mathf.Clamp(rect.width/240f,.55f,1.46f);
            for(int n=0;n<2*grade;n++){
                float u=(progress-.068f*n)/.78f;
                if(u<=0||u>=1)continue;
                float pulse=Sin(Mathf.PI*u);
                float size=unit*(grade==1?12:16)*pulse;
                float a=opacity*pulse;
                float sx=(n==1||n==2)?1:-1;
                float sy=(n&1)==0?-1:1;
                float gap=(5+27*u*u)*unit;
                var p=new Vector2(rect.center.x+sx*(rect.width*.5f+gap),rect.center.y+sy*(rect.height*.5f+gap*.72f));
                var key=grade==1?Sky:(n==0||n==1?Sun:Mint);
                Diamond(p.x,p.y,size*1.56f,Alpha(key,.17f*a));
                Diamond(p.x,p.y,size*.79f,Alpha(key,.97f*a));
                Stroke(p-Vector2.up*size*1.7f,p+Vector2.up*size*1.7f,Alpha(Ivory,a),1.65f*unit);
                Stroke(p-Vector2.right*size,p+Vector2.right*size,Alpha(Ivory,a),1.4f*unit);
                Diamond(p.x,p.y,size*.39f,Alpha(Color.white,a));
                if(grade==2){
                    float dust=unit*(20+45*u);
                    Diamond(p.x+sx*dust*.46f,p.y-sy*dust,size*.42f,Alpha(key,a));
                    Diamond(p.x-sx*dust*.95f,p.y+sy*dust*.64f,size*.25f,Alpha(Ivory,a));
                }
            }
        }
        void Prism(Vector2 pos,float radius,Color key,float alpha,float rotation)
        {
            if(radius<.01f||alpha<.005f)return;
            var m=GUI.matrix;
            G.Rotate(rotation,pos);
            Diamond(pos.x,pos.y,radius*1.42f,Alpha(key,.14f*alpha));
            Diamond(pos.x,pos.y,radius,Alpha(key,.92f*alpha));
            Diamond(pos.x,pos.y,radius*.61f,Alpha(Ink,alpha));
            Diamond(pos.x,pos.y,radius*.34f,Alpha(Ivory,alpha));
            GUI.matrix=m;
        }
        void Traces(float t,float alpha)
        {
            if(alpha<=0)return;
            var route=Channel;
            float k=Ease(.06f,.40f,t);
            float collapse=Ease(.71f,1.21f,t);
            float a=alpha*k*(1-collapse);
            if(a<=0)return;
            Color ink=summonColors[route],other=signalColors[route];
            float span=1-.6f*collapse;
            if(route==1){
                int stars=Mathf.Clamp(db.cards[Shot.id].level,1,12);
                for(int j=0;j<stars;j++){
                    var u=Rot2(j*(Tau/stars)+t*.8f);
                    var pos=origin+u*318*span;
                    float v=Ease(.12f+.038f*j,.33f+.038f*j,t);
                    Prism(pos,28,ink,a*v,20*t);
                    if(v>.56f)Diamond(pos.x,pos.y,9,Alpha(Ivory,v*a));
                }
            }else if(route==4){
                var arrows=db.cards[Shot.id].original.arrows;
                for(int j=0;j<8;j++){
                    float theta=j*(Tau/8);
                    var dir=Rot2(theta);
                    var n=new Vector2(-dir.y,dir.x);
                    bool on=arrows!=null&&Array.IndexOf(arrows,compass[j])>=0;
                    var pos=origin+dir*(345+18*(1-k)+9*Sin(t*6+j))*span;
                    for(int s=0;s<2;s++){
                        var p=pos-dir*(19*s);
                        var col=on?Alpha(s==0?Ivory:other,a):Alpha(ink,a*.57f);
                        float w=on?10:4;
                        Stroke(p-dir*20+n*25,p,col,w);Stroke(p,p-dir*20-n*25,col,w);
                    }
                    if(on)Stroke(pos+dir*22,pos+dir*119,Alpha(other,a*(.36f+.32f*k)),3);
                }
            }else if(route==5){
                // The swinging marker follows a planar arc between the two visible scales.
                for(int j=8;j>=0;j--){
                    float theta=.92f*Sin(t*4.4f-1.56f-.039f*j);
                    var top=new Vector2(800,0);
                    var p=top+new Vector2(Sin(theta)*612,Cos(theta)*612);
                    var color=Color.Lerp(ink,other,.5f+.5f*Sin(theta));
                    Stroke(top,p,Alpha(Ivory,a*(j==0?.91f:.13f)),j==0?4:1.5f);
                    Prism(p,j==0?52:29,color,a*(j==0?1:.21f),-theta*57);
                }
            }else{
                int count=route==0?2:route==2?3:route==3?8:6;
                for(int n=0;n<count;n++){
                    float angle=n*Tau/count+t*(route==2?3.92f:1.4f);
                    var dir=Rot2(angle);
                    var p=origin+new Vector2(dir.x*486,dir.y*246)*span;
                    var c=n%2==0?ink:other;
                    Prism(p,27+Sin(t*5+n)*5,c,a,t*54);
                    if(route==3){
                        Stroke(p-Vector2.up*83,p,Alpha(other,a*.34f),6);
                        Stroke(p-Vector2.up*94,p,Alpha(Ivory,a),2);
                    }
                }
            }
        }
        void PresentMaterials(float t,float alpha)
        {
            int count=Math.Min(gifts.Count,8);
            if(t>1.23f||count==0||alpha<=0)return;
            for(int j=0;j<count;j++){
                float side=j-(count-1)*.5f;
                float pos=count==1?0:side*2/(count-1);
                float appear=EaseOut((t-.027f*j)/.34f);
                float fold=Ease(.61f+.011f*j,1.15f+.009f*j,t);
                float free=1-fold;
                float w=Mathf.Min(265,1190f/count),h=w*1.46f;
                Vector2 p=origin+new Vector2(side*(w+48),36+17*Mathf.Abs(pos));
                if(j<giftsAt.Count)p=Vector2.Lerp(giftsAt[j],p,appear);
                float yaw=pos*6*appear;
                float swirl=Sin(fold*Mathf.PI);
                switch(Channel){
                    case 0:
                        float s=pos<0?-1:1;
                        p=Vector2.Lerp(p,origin,fold)+Rot2(fold*5.31f+.38f)*swirl*s*221;
                        yaw+=fold*158*s;break;
                    case 1:
                        p=Vector2.Lerp(p,origin,fold)+new Vector2(-19*pos,-171*pos)*swirl;
                        yaw-=pos*fold*36;break;
                    case 2:
                        p=Vector2.Lerp(p,origin,fold)+Rot2(fold*4.68f+Tau*j/count)*swirl*224;
                        yaw+=fold*71;break;
                    case 3:
                        p=Vector2.Lerp(p,origin,fold)+Vector2.down*swirl*(155-31*j);
                        yaw-=pos*fold*10;break;
                    case 4:
                        p=Vector2.Lerp(p,origin,fold)+Vector2.up*swirl*(j%2==0?119:-119);
                        yaw=0;break;
                    case 5:
                        p=Vector2.Lerp(p,origin+new Vector2(pos*555,0),appear)-Vector2.up*fold*64;
                        yaw=-pos*5;break;
                    default:p=Vector2.Lerp(p,origin,fold)-Vector2.up*swirl*127;break;
                }
                float size=Mathf.Max(.01f,(.31f+.69f*appear)*(Channel==5?1-.17f*fold:1-fold*.99f))*h;
                var card=FaceRect(p,size);
                int id=gifts[j];
                Color glow=Channel==0||Channel==5?pos<0?summonColors[Channel]:signalColors[Channel]:hue;
                float fade=alpha*appear*(1-Ease(.88f,1,fold));
                FlatPrint(id,card,yaw,fade,glow,.96f);
                if(id<0||t>.9f)continue;
                var c=db.cards[id];
                string tag=Channel==5&&c.scale>0?"THANG   "+c.scale:Channel==1?
                    (c.tuner?"TUNER  •  CẤP ":"CẤP   ")+c.level:Channel==2?"CẤP   "+c.level:
                    Channel==4&&c.style=="link"?"LINK   "+c.level:null;
                if(tag!=null){
                    var label=Central(new Vector2(p.x,card.yMax+34),Mathf.Clamp(w,128,207),38);
                    Box(label,Alpha(Ink,fade),7);
                    Mid(Inset(label,3),tag,17,Alpha(glow,fade),Face.Bold,12);
                }
            }
        }
        void Stardust(Vector2 center,float t,float amount,float size,bool slam)
        {
            if(t<=0||t>=1||amount<=0)return;
            int number=slam?28:46;
            var safe=slam?Inset(Bounds(destination),-6):default;
            for(int j=0;j<number;j++){
                float u=Mathf.Clamp01((t-(j%5)*.025f)*(1.04f+.049f*(j%4)));
                float a=2.399963f*j;
                var d=Rot2(a);
                float amp=Mathf.Sin(u*Mathf.PI);
                float length=(.57f+Mathf.Repeat(.42421f*j,.55f))*size;
                var target=center+new Vector2(d.x,d.y*(slam?.74f:.89f))*length*(.16f+.91f*EaseOut(u));
                target.y+=(slam?62:104)*u*u;
                if(slam&&safe.Contains(target))continue;
                Color c=j%3==0?Sun:j%3==1?hue:Ivory;
                float alpha=Mathf.Clamp01(amount*amp*2);
                if(j%4==0){
                    Stroke(target-d*length*.21f*(1-u),target,Alpha(c,alpha*.7f),1.3f+amp);
                }else if(j%3==0){
                    float breadth=(4+(j%5)*1.2f)*amount*amp;
                    Diamond(target.x,target.y,breadth*1.4f,Alpha(c,alpha));
                    Stroke(target-Vector2.up*breadth*2,target+Vector2.up*breadth*2,Alpha(Ivory,alpha),1.6f);
                    Stroke(target-Vector2.right*breadth*1.5f,target+Vector2.right*breadth*1.5f,Alpha(Ivory,alpha),1.4f);
                }else{
                    float w=(j%5+4)*amp;
                    var matrix=GUI.matrix;G.Rotate(j*32+u*205,target);
                    Box(Central(target,w*1.42f,w*.91f),Alpha(c,alpha));
                    GUI.matrix=matrix;
                }
            }
        }
        void Arrival(Station zone,float p,int order,bool big)
        {
            if(zone==null||!zone.occupied)return;
            var place=PrintBounds(zone,zone.guard);
            var target=place.center;
            float finalH=zone.guard?place.width:place.height,finalW=zone.guard?place.height:place.width;
            float f=Ease(0,big?.97f:.86f,p);
            if(big&&force>=.46f){
                // Wind up in the last portrait, accelerate through contact. Never
                // ease to a stop above the slot. The stage absorbs the momentum.
                float dive=Mathf.InverseLerp(.52f,1,p);
                f=.25f*Ease(0,.72f,p)+.75f*dive*dive*dive;
            }
            float tail=1-f;
            bool entering=Shot.kind=="summon"||Shot.kind=="extra";
            bool turn=Shot.kind=="turncard",flip=Shot.kind=="flip";
            var pos=target;
            if(big){
                pos=Vector2.Lerp(origin-Vector2.up*15,target,f);
                pos.y-=Mathf.Sin(f*Mathf.PI)*84;
            }else if(!turn&&!flip){
                var from=order>0?new Vector2(800+order*53,392):new Vector2(target.x+(zone.side==0?33:-33),
                    zone.side==0?786:91);
                if(entering&&touchAt>.5f)from=QuickPortrait?QuickOrigin(target):target+new Vector2(0,-156);
                pos=Vector2.Lerp(from,target,f);
            }
            float heavy=big||entering?force:0;
            float initial=big?597:turn||flip?finalH:entering&&touchAt>.5f?258:finalH*1.13f;
            // Interpolate the two sizes together. A second interpolation on the already
            // shrunken height pinched the print halfway through its flight.
            float squeeze=Mathf.Lerp(initial,finalH,f);
            float width=Mathf.Lerp(turn||flip?finalW:initial*Prints.FaceW/Prints.FaceH,finalW,f);
            float lift=big?Ease(0,.195f,p):1;
            float scale=1+heavy*.23f*lift*(1-Ease(.77f,1,p));
            if(flip)width*=Mathf.Max(.014f,Mathf.Abs(Cos(f*Mathf.PI)));
            var rotation=Mathf.DeltaAngle(0,zone.yaw);
            if(turn||flip){
                // Turn from the actual previous pose in both directions, including a hidden defender.
                bool guard=previousView!=null?previousView.sides[zone.side].units[zone.index].guard:!zone.guard;
                if(guard!=zone.guard){
                    rotation+=(guard?90:-90)*tail;
                    var before=PrintBounds(zone,guard);
                    squeeze=Mathf.Lerp(guard?before.width:before.height,finalH,f);
                    width=Mathf.Lerp(guard?before.height:before.width,finalW,f);
                    if(flip)width*=Mathf.Max(.014f,Mathf.Abs(Cos(f*Mathf.PI)));
                }
            }else rotation*=Ease(.15f,1,f);
            if(big)rotation+=((zone.side==0?-1:1)*10*Sin(Mathf.PI*f)-tail);
            pos.y-=heavy*57*Ease(.14f,.82f,p)*(1-Mathf.Pow(Mathf.InverseLerp(.75f,1,p),2));
            float alpha=big||turn||flip?1:Ease(0,.16f,p);
            if(big&&force>=.46f){
                float dive=Ease(.61f,.88f,p)*(1-Ease(.93f,1,p));
                var direction=target-pos;
                if(direction.sqrMagnitude<225)direction=Vector2.up;
                direction.Normalize();
                var flank=new Vector2(-direction.y,direction.x);
                for(int i=0;i<14&&dive>0;i++){
                    float k=(i-6.5f)/6.5f;
                    var at=pos+flank*(k*width*.61f)-direction*(i%4*22);
                    var end=at-direction*(dive*(180+(i*139%250)));
                    Stroke(at,end,Alpha(hue,dive*.35f),8+i%4);
                    Stroke(at,Vector2.Lerp(at,end,.8f),Alpha(Ivory,dive*.81f),i%3+1);
                }
            }
            var card=Central(pos,width*scale,squeeze*scale);
            int face=zone.concealed||flip&&f<.5f?-1:zone.id;
            if(order==0)ShownId=face;
            FlatPrint(face,card,rotation,alpha,hue,tail*(big?1:.51f),big?-1:p);
        }
        // The small portrait folds into the print where the normal flight starts.
        // Clamp the rise on the opponent's half, below the buttons and above its slot.
        const float QuickFlight=.59f;
        Vector2 QuickOrigin(Vector2 target)=>new Vector2(target.x,Mathf.Max(272,target.y-117));
        void DrawReaction(float t)
        {
            if(t>=QuickFlight+.08f||destination==null)return;
            float u=Mathf.Clamp01(t/(QuickFlight+.08f));
            float rise=Ease(0,.16f,t);
            float fold=Ease(QuickFlight-.08f,QuickFlight+.08f,t);
            float alpha=rise*(1-fold);
            if(alpha<.001f)return;
            var anchor=QuickOrigin(Bounds(destination).center);
            float size=(296+36*Sin(Mathf.PI*u))*Mathf.Lerp(.83f,1,rise)*Mathf.Lerp(1,.75f,fold);
            var center=anchor-new Vector2(0,19*Sin(u*Mathf.PI));
            bool painted=false;
            ShowPortrait(Central(center,size,size),u,alpha,ref painted);
            if(painted)JewelBeat(Shot.id,Central(center,size*.68f,size*.63f),u,alpha);
            PortraitOnScreen=painted;
        }
        public void DrawPrints()
        {
            if(!Busy||Event.current.type!=EventType.Repaint)return;
            PortraitOnScreen=false;
            if(FullOverlay){DrawBeat();return;}
            if(!reduced&&!dramatic){DrawBeat();Fragments();DrawLifeFeedback();}
            if(contact){
                if(destination==null)return;
                var point=Bounds(destination).center;
                Signal(SinceContact,point,1,true);
                Stardust(point,SinceContact/.54f,force,121+force*185,true);
                if(!destination.concealed)JewelBeat(destination.id,PrintBounds(destination,destination.guard),SinceContact/.47f,1);
                return;
            }
            float t=Elapsed;
            float exit=touchAt-.542f;
            if(dramatic){
                var alpha=Ease(0,.36f,t)*(1-Ease(exit-.13f,touchAt-.16f,t));
                Signal(t,origin,alpha);
                Traces(t,alpha);
                PresentMaterials(t,alpha);
                Stardust(origin,(t-1.13f)/1.07f,1,728,false);
                if(t>=1.06f && t<exit){
                    float enter=EaseOut((t-1.06f)/.35f);
                    float beat=Sin(Mathf.PI*Ease(1.16f,1.58f,t));
                    float reveal=Ease(1.57f,1.78f,t)*(1-Ease(exit-.24f,exit,t));
                    float progress=Mathf.InverseLerp(1.57f,exit,t);
                    bool painted=false;
                    float breathe=6*Sin(3.3f*t-4.5f);
                    var center=origin+new Vector2(0,breathe-19);
                    if(reveal>0 && !prints.Pending(Shot.id) && !prints.Customized(Shot.id)){
                        float size=(650+13*Sin(progress*Mathf.PI))*(1.13f-.13f*reveal);
                        ShowPortrait(Central(center,size,size),progress,reveal,ref painted);
                    }
                    PortraitOnScreen=painted;
                    var k=painted?1-reveal:1f;
                    if(k>.001f){
                        var here=Vector2.Lerp(origin+Vector2.up*21,origin,enter);
                        here.y+=breathe*(1-Ease(exit-.4f,exit,t))-15*enter;
                        float h=enter*(602+beat*31+Sin((t-1.4f)*2.7f)*5);
                        var card=FaceRect(here,h*(.83f+.17f*k));
                        float angle=-(1-enter)*47+1.1f*Sin((t-1.3f)*3);
                        FlatPrint(Shot.id,card,angle,Mathf.Min(1,k*1.12f),hue,.79f+.19f*Cos(6*t),Mathf.InverseLerp(1.14f,1.69f,t));
                        ShownId=Shot.id;
                    }else ShownId=-1;
                }
            }
            if(QuickPortrait)DrawReaction(t);
            float start=dramatic?exit:QuickPortrait?QuickFlight:0;
            bool flying=(dramatic||simpleFly)&&t>=start;
            if(flying){
                float p=Mathf.InverseLerp(start,touchAt,t);
                Arrival(destination,p,0,dramatic);
                for(int j=0;j<secondary.Count;j++)
                    Arrival(secondary[j],Mathf.InverseLerp(.04f*(j+1),1,p),j+1,false);
            }
        }
    }
}
