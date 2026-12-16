using System;
using System.Collections;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class Prints
    {
        // Only the explicit QA scenario reads back GPU memory. A missing shader must fail the test.
        public Color32[] SampleTrim(int grade)
        {
            var texture=Trim(grade);
            if(!texture||!texture.IsCreated())throw new InvalidOperationException("Missing trim "+grade);
            var previous=RenderTexture.active;
            var pixels=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);
            try{
                RenderTexture.active=texture;
                pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0,false);
                return pixels.GetPixels32();
            }finally{
                RenderTexture.active=previous;
                UnityEngine.Object.Destroy(pixels);
            }
        }
    }

    internal sealed partial class DuelClient
    {
        void CheckFinish(Station slot,int id,int grade,bool hidden=false)
        {
            Verify(slot!=null&&slot.occupied&&slot.face.enabled&&slot.id==id&&slot.concealed==hidden,
                "expected print at rev "+Board.rev);
            Verify(prints.Finish(id)==grade,"print grade "+db.Name(id));
            var block=new MaterialPropertyBlock();
            slot.face.GetPropertyBlock(block);
            Verify(block.GetTexture("_MainTex")==prints.Get(hidden?-1:id)&&
                Mathf.Approximately(block.GetFloat("_Finish"),hidden?0:grade),
                "visible finish "+slot.zone+" "+slot.index+" at rev "+Board.rev);
        }

        void CheckRimPixels()
        {
            var silver=prints.SampleTrim(1);
            var prism=prints.SampleTrim(2);
            const int w=384,h=618;
            Verify(silver.Length==w*h&&prism.Length==w*h,"trim size");
            int ink=0,distinct=0;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int k=y*w+x;
                var a=silver[k];var b=prism[k];
                if(x>=16&&x<w-16&&y>=16&&y<h-16&&(a.a>0||b.a>0))
                    throw new InvalidOperationException("Trim overlaps print at "+x+","+y);
                if(a.a<215||b.a<215)continue;
                ink++;
                if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>60)distinct++;
            }
            Verify(ink>14000&&distinct>ink/3,"visible independent edges "+ink+"/"+distinct);
            Debug.Log("TRIM • clear centre • "+ink+" opaque pixels • "+distinct+" distinct");
        }

        IEnumerator FinishTest()
        {
            // Borrow only the settled review display. Never start or resume a live match.
            Verify(isReview&&!stage.Busy&&!waitingForSeal&&probeName!=null,"idle impact review");
            var previous=packet;
            var saved=match;
            var label=probeName;
            var duration=wait;
            int start=clipStart,end=endStep;
            bool play=playingReplay,reduce=profile.reduced,quiet=stage.reduced;
            void Preview(Tape tape,int rev,string title)
            {
                match=new MatchFile{tape=tape,home=tape.decks[0].name,away=tape.decks[1].name,
                    mine=saved.mine,rival=saved.rival};
                probeName=title;clipStart=0;endStep=tape.moves.Length;
                packet=Engine.Review(tape,rev);
                stage.State(Board);
            }
            try{
                playingReplay=profile.reduced=stage.reduced=false;
                var chapter=tutorials.clips[0];
                Preview(chapter.tape,17,chapter.label);
                yield return Frames(3);
                // N in defence, R in attack, SR Link on the opposite side, UR Synchro.
                CheckFinish(stage.Find(Zone.Unit,0,0),db.Id("CE1-MM4"),0);
                CheckFinish(stage.Find(Zone.Unit,0,3),db.Id("MM-10"),0);
                CheckFinish(stage.slots.Find(s=>s.zone==Zone.Unit&&s.side==1&&s.id==db.Id("AH-E1")),db.Id("AH-E1"),1);
                CheckFinish(stage.Find(Zone.Unit,0,2),db.Id("MM-E1"),2);
                CheckFinish(stage.Find(Zone.Deck,0),-1,0);
                Snap("finish-grades");
                CheckRimPixels();
                foreach(var card in new[]{"MM-01","MM-E1"}){
                    Inspect(db.Id(card));
                    yield return Frames(3);
                    Snap("finish-"+card+"-close");
                    ClosePopup();
                }

                var album=new AlbumExamples(db);
                foreach(var code in new[]{"Q1","PK14"}){
                    int id=db.Id(code),grade=code=="Q1"?2:1;
                    var tape=album.Example(id,out int step);
                    Preview(tape,step,db.Name(id));
                    yield return Frames(3);
                    // The owner knows the id even while the table must show a plain back.
                    var set=stage.Find(Zone.Back,0,tape.moves[step].from);
                    CheckFinish(set,id,grade,true);
                    Snap("finish-"+code+"-set");
                    Preview(tape,step+1,db.Name(id));
                    yield return Frames(3);
                    Verify(Array.Exists(Board.cues,c=>c.side==0&&c.id==id&&c.kind=="trap"),"trap revealed "+code);
                    Verify(!set.occupied&&!set.face.enabled,"no residual face "+code);
                    CheckFinish(stage.Find(Zone.Grave,0),id,grade);
                    Snap("finish-"+code+"-revealed");
                }
            }finally{
                packet=previous;match=saved;probeName=label;wait=duration;clipStart=start;endStep=end;
                playingReplay=play;profile.reduced=reduce;stage.reduced=quiet;
                stage.State(Board);
            }
            Debug.Log("FINISH • N R SR UR • hidden and revealed");
        }
    }
}
