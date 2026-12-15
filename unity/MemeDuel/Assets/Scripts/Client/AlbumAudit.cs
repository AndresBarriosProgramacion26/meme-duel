using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class CollectionRoom
    {
        internal void InspectExample(int id)
        {
            Select(id,false);
            modal=Window.Inspect;
        }
        internal bool Showing(int id)=>selected==id&&modal==Window.Inspect;
        internal string Draft=>string.Join("|",main)+" / "+string.Join("|",extra)+" / "+dirty;
    }

    internal sealed partial class DuelClient
    {
        IEnumerator AlbumTest()
        {
            profile.home=db.Preset("meo");profile.first=0;seedForTest=981;
            StartGame(-1,true);EndDeal();Hint();Do(picked);Home();
            var file=Journal.PathOf("table");
            string checkpoint=File.ReadAllText(file);
            string native=Engine.Save();
            Change(Place.Archive);clipPage=1;yield return Drawn;
            yield return Press("Mở kho tranh 2D");yield return Drawn;
            Verify(page==Place.Library&&AnimatedTotal>0,"animated gallery");
            Snap("moving-library");
            yield return Press("Xem trên sân");
            Verify(FromAlbum&&SpotlightArt.Supports(db.cards[exampleId].original.code),"direct player");
            yield return Press("Về chi tiết lá");
            EscapeLibrary();EscapeLibrary();Home();
            OpenLibrary(true);
            yield return Drawn;yield return Drawn;
            var draft=libraryRoom.Draft;
            Verify(examples.Count==db.Playable,"example for every playable card");
            int spells=0,traps=0,monsters=0,pictures=0,steps=0;
            for(int id=0;id<db.cards.Length;id++){
                var c=db.cards[id];
                string code=c.original.code;
                if(c.original.held){Verify(!examples.Has(id),"suspended print "+code);continue;}
                var tape=examples.Example(id,out int step);
                var start=Engine.Review(tape,step);
                var move=tape.moves[step];
                var index=Array.IndexOf(start.state.actions,move);
                Verify(index>=0&&start.state.actor==0&&(start.source[index]==id||start.via[index]==id),"example source "+code);
                packet=start;
                Verify(VerbLabel(index).Length>0&&TargetText(index)!=null,"example label "+code);
                string heading=ExampleOutcome.Heading(db,id,start,index,VerbLabel(index));
                string before=ExampleOutcome.Before(db,id,start,index,TargetText(index));
                Verify(!string.IsNullOrWhiteSpace(heading)&&!string.IsNullOrWhiteSpace(before)&&before.Length<=70,"example plan "+code);
                bool monster=c.kind=="monster";
                if(monster)monsters++;else if(c.kind=="trap")traps++;else spells++;
                bool seen=false;
                for(int n=step+1;n<=tape.moves.Length;n++){
                    var next=Engine.Review(tape,n);
                    steps++;
                    if(n==tape.moves.Length){
                        string outcome=ExampleOutcome.After(db,id,start,next,index);
                        Verify(!string.IsNullOrWhiteSpace(outcome)&&outcome.Length<=70,"example outcome "+code);
                    }
                    Verify(next.state.rev==n&&Array.TrueForAll(next.state.sides[1].hand,k=>k<0),"example privacy "+code);
                    foreach(var e in next.state.cues){
                        if(e.side!=0||e.id!=id)continue;
                        if(monster&&(e.kind=="summon"||e.kind=="extra")&&e.slot>=0){
                            var u=next.state.sides[0].units[e.slot];
                            seen|=u.id==id&&!u.hidden;
                        }else if(!monster)seen|=e.kind==(c.kind=="trap"?"trap":"spell");
                    }
                }
                Verify(seen,"demonstration missing "+code);
                // Let the real player run at least one full example of every animated
                // print, plus a normal summon, a spell, a chain and a missing image.
                bool hero=SpotlightArt.Supports(code);
                if(!hero&&code!="MM-03"&&code!="PN25"&&code!="MM-E3"&&code!="PK14"&&code!="CK-E2"){
                    if(id%30==0)yield return Drawn;
                    continue;
                }
                libraryRoom.InspectExample(id);yield return Drawn;
                if(code=="MM-E1"||code=="PK14")Snap("card-"+code);
                yield return Press("Xem trên sân");
                Verify(page==Place.Arena&&FromAlbum&&Board.rev==step&&clipStart==step,"open example "+code);
                if(code=="MM-E1"||code=="PK14"||code=="PN25")Snap("start-"+code);
                if(step>0&&code=="PK14"){
                    yield return Press("Tạm dừng",0);
                    yield return Press("Xem từ đầu ván");
                    Verify(Board.rev==0&&clipStart==0,"rewind example");
                    yield return Press("Đến nước minh họa");
                    Verify(Board.rev==step&&clipStart==step,"recover example");
                    yield return Press("Đọc lá");
                    Verify(overlay==Overlay.Inspect&&inspectId==id,"correct reference");
                    yield return Press("Quay lại");
                }
                bool art=false;
                for(int frameNo=0;frameNo<1800&&(playingReplay||stage.Busy);frameNo++){
                    yield return Drawn;
                    if(!art&&stage.PortraitOnScreen&&stage.SummonedCode==code&&stage.Elapsed>=(stage.QuickPortrait?.35f:2.05f)){
                        if(stage.QuickPortrait)Verify(stage.Channel<0&&!stage.Spotlight&&stage.Weight==0,"simple arrival "+code);
                        art=true;pictures++;Snap("art-"+code);
                    }
                }
                Verify(!playingReplay&&!stage.Busy&&Board.rev==endStep&&stage.AtRest,"example ends "+code);
                if(hero)Verify(art,"expected hero drawing "+code);
                if(code=="MM-E1"||code=="PK14"||code=="PN25")Snap("end-"+code);
                yield return Press("Về chi tiết lá");
                Verify(page==Place.Library&&libraryRoom.Showing(id)&&libraryRoom.Draft==draft,"same album state "+code);
            }
            Verify(pictures==AnimatedTotal,"animation coverage");
            Verify(checkpoint==File.ReadAllText(file)&&native==Engine.Save(),"examples do not advance live game");
            Debug.Log("Album PASS • "+monsters+" summons • "+spells+" spells • "+traps+" traps • "+steps+" steps • "+pictures+" moving prints");
        }
    }
}
