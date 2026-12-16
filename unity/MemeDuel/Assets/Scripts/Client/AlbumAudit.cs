using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class CollectionRoom
    {
        internal string SampleState=>JsonUtility.ToJson(draft)+"|"+JsonUtility.ToJson(saved)+"|"+undo.Count+"|"+dirty+
            "|"+selected+"|"+page+"|"+deckPage+"|"+query+"|"+onExtra+"|"+isEditor+"|"+fromDeck;
        internal uint SampleSeed=>sampleSeed;
        internal bool ShowingSample(int at)
        {
            if(modal!=Window.Sample||sampleAt!=at||sample.Length!=5)return false;
            // A normal first player will already have drawn one more card.
            var tape=new Tape{version=db.version,first=0,seed=sampleSeed,
                decks=new[]{draft,db.decks[0]},moves=Array.Empty<Move>()};
            var dealt=Engine.Review(tape,0).state.sides[0].hand;
            if(dealt.Length!=6)return false;
            for(int i=0;i<5;i++)if(sample[i]!=dealt[i]||db.cards[sample[i]].original.held)return false;
            return true;
        }

        internal int SampleCard=>sample[sampleAt];
        internal void ReadForTest(int id)=>Select(id,false);

        // This deliberately invalid shelf never sees the player's slots or Journal.
        internal CollectionRoom TestShelf()
        {
            var room=new CollectionRoom(db,prints,examples,showExample,openSeal){readOnly=true,onShelf=true};
            room.CountArt();
            room.LoadDeck(draft,true);
            Deck Copy(string suffix)
            {
                var item=draft.Copy();
                item.id="audit-"+room.slots.Count;
                item.name+=suffix;
                room.slots.Add(item);
                return item;
            }
            Copy("");
            var shortDeck=Copy(" · 39");Array.Resize(ref shortDeck.main,39);
            var longDeck=Copy(" · 41");Array.Resize(ref longDeck.main,41);longDeck.main[40]=longDeck.main[0];
            var extraDeck=Copy(" · 16");extraDeck.extra=new string[16];
            Array.Fill(extraDeck.extra,db.cards[db.Id("LK-E5")].original.id);
            var duplicate=Copy(" · ×4");Array.Fill(duplicate.main,duplicate.main[0],0,4);
            foreach(string code in new[]{"N4","N22","BR-12","BR-13"})
                Copy(" · "+code).main[0]=db.cards[db.Id(code)].original.id;
            for(int i=0;i<room.slots.Count;i++)
            {
                var deck=room.slots[i];
                string message=room.ShelfIssue(deck);
                if((message==null)!=(i==0)||!ReferenceEquals(message,room.ShelfIssue(deck))||
                   i>=5&&!message.Contains(db.cards[db.Id(deck.main[0])].original.code))
                    throw new InvalidOperationException("Wrong saved deck status "+deck.name);
            }
            var repaired=draft.Copy();
            repaired.id=duplicate.id;
            if(room.ShelfIssue(repaired)!=null)throw new InvalidOperationException("Stale invalid deck status");
            room.modal=Window.Shelf;
            return room;
        }

        internal void CheckLocalizedSearch()
        {
            string original=DuelLanguage.Code, oldQuery=query;
            int oldSelection=selected;
            bool oldSource=fromDeck;
            var terms=new[]{"cộng dồn tối đa","archetype","関連する表側","연관 아군","关联表侧","相關表側",
                "arquetipo","arquétipo","archétype","Verbündeten","archetipo"};
            try
            {
                for(int i=0;i<DuelLanguage.Codes.Length;i++)
                {
                    string lang=DuelLanguage.Codes[i];
                    if(!DuelLanguage.Select(lang)||i>0&&DuelLanguage.Exact(DrawFive)==DrawFive)
                        throw new InvalidOperationException("Missing hand labels in "+lang);
                    query=terms[i];
                    Filter();
                    if(!results.Contains(db.Id("Q15"))||results.Exists(id=>db.cards[id].original.held))
                        throw new InvalidOperationException("Missing translated effect "+lang+" / "+query);
                    if(lang!="en"&&lang!="vi")continue;
                    query=lang=="vi"?"Phá 1 quái địch ngửa có công hiện tại không quá 2.000":"destroy 1 face-up enemy monster";
                    Filter();
                    if(!results.Contains(db.Id("VC3")))
                        throw new InvalidOperationException("A target in effect text became a type filter");
                }
                DuelLanguage.Select("vi");
                query="archetype";
                Filter();
                if(results.Contains(db.Id("Q15")))throw new InvalidOperationException("Stale English effect index");
            }
            finally
            {
                DuelLanguage.Select(original);
                query=oldQuery;
                Filter();
                Select(oldSelection,oldSource);
            }
        }

        internal void InspectExample(int id)
        {
            Select(id,false);
            modal=Window.Inspect;
        }
        internal bool Showing(int id)=>selected==id&&modal==Window.Inspect;
        internal bool HasSource(int id)=>sourceVisible&&sourceSelection==id;
        internal void ChangeDraftForTest()=>Edit(main[0],-1);
        internal string Draft=>string.Join("|",main)+" / "+string.Join("|",extra)+" / "+dirty;
    }

    internal sealed partial class DuelClient
    {
        IEnumerator WaitForOriginalPieces()
        {
            for(int i=0;i<400&&clipDraft.Probing;i++)yield return Drawn;
            yield return Drawn;
            Verify(!clipDraft.Probing&&clipDraft.Source==null,"six prints ready in local clip editor");
        }

        IEnumerator ReadCollectionRules(int id,Rect body,int scale,string key)
        {
            var card=db.cards[id];
            string expected=DuelLanguage.Exact(card.text)+DuelLanguage.Exact(card.recipe);
            int previousScale=profile.readerScale;
            var callback=G.Drawn;
            try
            {
                profile.readerScale=scale;
                string current=null;
                int size=0;
                bool fits=false;
                G.Drawn=(_,text,rect,style)=>{
                    if(G.Block||rect!=body)return;
                    current=text;size=style.fontSize;
                    fits=style.CalcHeight(new GUIContent(text),rect.width)<=rect.height;
                };
                yield return Drawn;
                string seen="";
                while(true)
                {
                    Verify(!string.IsNullOrEmpty(current)&&fits&&size==18+3*scale,key+" readable at requested size");
                    if(seen.Length==0)Snap(key);
                    seen+=current;
                    Verify(expected.StartsWith(seen,StringComparison.Ordinal),key+" translated page");
                    if(seen==expected)break;
                    int at=controls.FindLastIndex(c=>c.label=="Sau"&&c.rect.xMax==body.xMax&&c.rect.yMax==body.y-8);
                    Verify(at>=0,key+" next rules page");
                    current=null;
                    yield return HitPoint(controls[at].rect.center,key);
                }
            }
            finally{profile.readerScale=previousScale;G.Drawn=callback;}
        }

        IEnumerator ShelfAndReaderTest()
        {
            var original=libraryRoom;
            try
            {
                libraryRoom=original.TestShelf();
                yield return Drawn;
                Snap("deck-status");
                yield return Press("Đóng");
                int id=db.Id("LK-E5");
                libraryRoom.ReadForTest(id);
                yield return ReadCollectionRules(id,new Rect(54,491,294,180),2,"rules-editor");
                yield return Press("Phóng to");
                yield return ReadCollectionRules(id,new Rect(742,414,619,300),1,"rules-print");
                yield return Press("Tiếp tục sửa");
                EscapeLibrary();
                libraryRoom.ReadForTest(id);
                yield return ReadCollectionRules(id,new Rect(54,567,390,221),0,"rules-collection");
            }
            finally{libraryRoom=original;}
            yield return Drawn;
            Debug.Log("Album • shelf validity and full card text in collection, editor and inspection");
        }

        IEnumerator SampleTest()
        {
            const string draw="Rút thử 5 lá";
            libraryRoom.CheckLocalizedSearch();
            yield return Drawn;
            var original=libraryRoom.SampleState;
            yield return Press(draw);
            Verify(libraryRoom.ShowingSample(0),"opening hand in editor");
            uint seed=libraryRoom.SampleSeed;
            yield return Press("sample/4");
            Verify(libraryRoom.ShowingSample(4),"read fifth card without changing the draft");
            yield return ReadCollectionRules(libraryRoom.SampleCard,new Rect(526,590,942,135),2,"sample-hand");
            yield return Press("Rút lại");
            Verify(libraryRoom.ShowingSample(0)&&libraryRoom.SampleSeed!=seed,"fresh sample");
            yield return Press("Quay lại");
            Verify(libraryRoom.SampleState==original,"editor unchanged after sample");
            libraryRoom.ChangeDraftForTest();
            yield return Drawn;
            Verify(!controls.Exists(c=>c.label==draw),"no sample for 39-card draft");
            yield return Press("Hoàn tác");
            Verify(!libraryRoom.HasDraft,"undo incomplete draft");
            EscapeLibrary();
            yield return Drawn;
            var gallery=libraryRoom.SampleState;
            yield return Press(draw);
            Verify(libraryRoom.ShowingSample(0),"opening hand in collection");
            yield return Press("Đóng");
            Verify(libraryRoom.SampleState==gallery,"gallery unchanged after sample");
            yield return Press("SỬA BỘ");
            Debug.Log("Album • test hand, redraw, invalid draft and localized rules in all languages");
        }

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
            yield return ShelfAndReaderTest();
            yield return SampleTest();
            Verify(libraryRoom.Draft==draft&&checkpoint==File.ReadAllText(file)&&native==Engine.Save(),
                "test draws do not change deck, save or live game");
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
            libraryRoom.ChangeDraftForTest();
            var changed=libraryRoom.Draft;
            Verify(libraryRoom.HasDraft&&changed!=draft,"edit before watching the six pieces");
            libraryRoom.InspectExample(db.Id("X1"));yield return Drawn;
            yield return Press("Gốc meme");
            for(int i=1;i<=6;i++){
                string code="X"+i;
                if(i>1)yield return Press("Mảnh "+code);
                if(i==3)Snap("source-X3");
                yield return Press("Xem sáu lá và clip X1");
                Verify(page==Place.ClipRoom&&clipFromLibrary&&draftDeck,"clip route "+code);
                yield return WaitForOriginalPieces();
                if(i==3){
                    Snap("preview-from-X3");
                    yield return Press("Xem Phá Phong Ấn");
                    Verify(page==Place.Arena&&isReview&&fromClipRoom&&clipFromLibrary&&draftDeck,"preserve editor in replay");
                    Verify(reel.clips[archivePick].key=="seal","real six-piece tape");
                    ExitReview();yield return WaitForOriginalPieces();
                }
                if(i%2==0){Back();yield return Drawn;}else yield return Press("Về gốc meme");
                Verify(page==Place.Library&&!clipFromLibrary&&libraryRoom.HasSource(db.Id(code))&&
                       libraryRoom.Showing(db.Id("X1"))&&draftDeck&&libraryRoom.Draft==changed,"return to "+code);
            }
            yield return Press("Về chi tiết lá");
            Verify(libraryRoom.Showing(db.Id("X1"))&&!libraryRoom.HasSource(db.Id("X6")),"original selection");
            Debug.Log("Album • six fragments • editor retained");
            Verify(checkpoint==File.ReadAllText(file)&&native==Engine.Save(),"examples do not advance live game");
            Debug.Log("Album PASS • "+monsters+" summons • "+spells+" spells • "+traps+" traps • "+steps+" steps • "+pictures+" moving prints");
        }
    }
}
