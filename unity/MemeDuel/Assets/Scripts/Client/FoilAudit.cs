using System;
using System.Collections;
using UnityEngine;
using static MemeDuel.G;

namespace MemeDuel
{
    internal sealed partial class CollectionRoom
    {
        internal bool BackShown=>flipped;
    }
    internal sealed partial class Prints
    {
        public Vector2 InspectionAngle=>view;
        public bool InspectPerspective=>stage.Ready&&stage.ExtentX<=1.075f&&stage.ExtentY<=1.013f&&stage.VanishingRatio>1.01f;
        // Inspect the GPU result as well as the model. A valid rotation with an
        // invalid render matrix used to leave a stationary or black rectangle.
        internal float CheckView(int dir)
        {
            if(!stage.Ready)throw new InvalidOperationException("No collector mesh");
            var target=stage.AuditImage;
            var saved=RenderTexture.active;
            int w=target.width,h=target.height;
            var sample=new Texture2D(w,h,TextureFormat.RGBA32,false);
            try{
                RenderTexture.active=target;
                sample.ReadPixels(new Rect(0,0,w,h),0,0,false);
                var pixels=sample.GetPixels32();
                int a=0,b=0,body=0,top=0,ink=0;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    var c=pixels[y*w+x];
                    if(c.a<240)continue;
                    if(x==w*30/100)a++;
                    if(x==w*70/100)b++;
                    if(c.r>197&&c.g>177&&c.b>125){
                        if(y<h*.31f)body++;else if(y>h*.69f)top++;
                    }
                    if(c.r+c.g+c.b>110)ink++;
                }
                float skew=(a-b)/(float)h;
                Debug.Log("Collector • view "+dir+" • spans "+a+" / "+b+" • body "+body+" • header "+top);
                if(body<32000||ink<97500||a<650||b<650||
                   (dir==0?Mathf.Abs(skew)>.008f:skew*dir<.047f))
                    throw new InvalidOperationException("Invalid projected print "+dir+" "+skew);
                return skew;
            }finally{RenderTexture.active=saved;UnityEngine.Object.Destroy(sample);}
        }
        public void AuditSurface(int grade)
        {
            int id=library.Id("MM-E1");
            if(!Subject(id))throw new InvalidOperationException("Missing hand trace");
            var target=Surface(grade,id,true,new Vector2(.3f,-.5f));
            if(!target)throw new InvalidOperationException("No surface "+grade);
            var saved=RenderTexture.active;
            var sample=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try{
                RenderTexture.active=target;
                sample.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                var values=sample.GetPixels32();
                long art=0,name=0,level=0,trim=0;
                int strong=0,rules=0;
                for(int y=0;y<1062;y++)for(int x=0;x<660;x++){
                    int a=values[y*660+x].a;
                    if(x>=31&&x<629&&y>30&&y<338)rules=Math.Max(rules,a);
                    if(x>=36&&x<624&&y>=340&&y<940){art+=a;if(a>80)strong++;}
                    if(x>=36&&x<517&&y>=951&&y<1033)name+=a;
                    if(x>=529&&x<628&&y>=951&&y<1033)level+=a;
                    if(x>=4&&x<20&&y>34&&y<1020)trim+=a;
                }
                Debug.Log("Foil "+grade+" • text "+rules+" • art "+art+" • highlights "+strong+
                    " • name "+name+" • level "+level+" • trim "+trim);
                if(rules>0||name<100000||(grade==1?(art!=0||trim<50000):(art<120000||strong<2||trim<50000))||
                   (grade==3?level<180000:level>0))throw new InvalidOperationException("Unsafe or invisible foil "+grade);
            }finally{RenderTexture.active=saved;UnityEngine.Object.Destroy(sample);}
        }
    }

    internal sealed partial class DuelClient
    {
        IEnumerator InspectEvent(EventType kind,Vector2 at)
        {
            G.Probe=tip=at;prints.inspectProbe=kind;
            yield return Drawn;
            Verify(Consumed&&prints.inspectProbe==EventType.Ignore,"inspect input "+kind+" held="+prints.HeldToInspect+" consumed="+Consumed+" probe="+prints.inspectProbe+" at "+at);
        }
        IEnumerator FoilReel(bool film)
        {
            if(film){
                RaritySamples();
                matchingPrint=true;
                Mark("Bốn chất liệu trên cùng một hình");
                yield return Frames(101);
                printIndex=null;
            }else{
                for(int grade=1;grade<=3;grade++)prints.AuditSurface(grade);
                Verify(prints.Stock(-1)==0&&prints.Stock(db.Id("CE1-MM4"))==0,"backs and N use plain stock");
            }
            OpenLibrary(false);
            int id=db.Id(printSamples[0]);libraryRoom.InspectExample(id);
            yield return Frames(3);
            Vector2 center=Control("Lật lá");
            for(int i=0;i<4;i++){
                id=db.Id(printSamples[i]);
                libraryRoom.InspectExample(id);
                Mark(printGrades[i]+" • "+db.Name(id)+" • "+treatments[i]);
                if(film)audioBus.Cue("flip");
                yield return Frames(film?23:4);
                if(!film){prints.CheckView(0);Snap(printGrades[i]+"-still");}
                tip=tapAt=center;tapFrame=frame;
                if(film)cursorOpacity=.93f;
                yield return InspectEvent(EventType.MouseDown,center);
                int count=film?(i==0?50:i==3?162:86):22;
                for(int n=1;n<=count;n++){
                    float f=(float)n/count;
                    float a=f*Mathf.PI*(i==3?2.03f:1.54f);
                    float ease=Mathf.SmoothStep(0,1,f*5);
                    var position=center+ease*new Vector2(Mathf.Cos(a)*192,Mathf.Sin(a)*134);
                    yield return InspectEvent(EventType.MouseDrag,position);
                    if(!film&&n==11)Snap(printGrades[i]+"-tilt");
                }
                Verify(prints.HeldToInspect&&!libraryRoom.BackShown&&prints.InspectionAngle.sqrMagnitude>.038f,"drag tilts without flipping "+i);
                Verify(prints.InspectPerspective,"mesh in frame and nearer edge magnified "+i);
                yield return InspectEvent(EventType.MouseUp,tip);
                Verify(!prints.HeldToInspect&&!libraryRoom.BackShown,"release does not flip "+i);
                G.Probe=noPointer;cursorOpacity=0;
                yield return Frames(film?22:4);
                if(!film){
                    for(int n=0;n<150&&prints.InspectionAngle.sqrMagnitude>0;n++)yield return Drawn;
                    Verify(prints.InspectionAngle==Vector2.zero,"returns to rest");
                    yield return InspectEvent(EventType.MouseDown,center);
                    yield return InspectEvent(EventType.MouseUp,center+Vector2.one);
                    Verify(libraryRoom.BackShown,"short tap still flips");
                    yield return Drawn;
                    yield return Press("Lật lá");
                }
            }
            if(film){
                RaritySamples();printView=-3;Mark("UR • Ánh sáng riêng trên nhân vật");yield return Frames(111);
                printView=-1;Mark("Bốn lá thật trong kho");yield return Frames(86);
            }else{
                yield return Frames(4);Snap("idle-a");
                yield return Frames(25);Snap("idle-b");
                profile.reduced=true;Apply();yield return Frames(3);Snap("no-motion-a");
                yield return Frames(11);Snap("no-motion-b");
                Verify(libraryRoom.Showing(id),"unchanged selection");
                foreach(int dir in new[]{-1,1}){
                    yield return InspectEvent(EventType.MouseDown,center);
                    yield return InspectEvent(EventType.MouseDrag,center+Vector2.right*(dir*185));
                    yield return Frames(3);
                    prints.CheckView(dir);
                    Snap(dir<0?"tilt-left":"tilt-right");
                    yield return InspectEvent(EventType.MouseUp,tip);
                    yield return Frames(2);
                }
                yield return InspectEvent(EventType.MouseDown,center);
                yield return InspectEvent(EventType.MouseDrag,center+Vector2.right*150);
                FinishDrag();
                Verify(!prints.HeldToInspect&&prints.InspectionAngle==Vector2.zero,"interrupted drag");
                Home();yield return Drawn;
                yield return DragSetup("duo",0);
                Inspect(db.Id("Q15"));yield return Frames(3);
                var p=new Vector2(497,477);
                yield return InspectEvent(EventType.MouseDown,p);
                yield return InspectEvent(EventType.MouseDrag,p+Vector2.up*135);
                yield return Drawn;
                Snap("table-inspect");
                yield return InspectEvent(EventType.MouseUp,p+Vector2.up*135);
                Verify(Board.rev==0&&!Carrying&&overlay==Overlay.Inspect,"inspection never plays a card");
            }
        }
    }
}
