using System;
using System.Collections;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        IEnumerator CuratedTest()
        {
            Verify(db.decks.Length==35&&db.curated.Length==4&&db.PlayIndex("bad-id")==-1,"deck pools");
            Verify(OpenVerified&&pickHome==0&&pickAway==1,"new player opens reviewed decks");
            Verify(!JsonUtility.FromJson<Profile>("{\"home\":6,\"away\":0}").preferVerified&&
                ReviewedPick("obsolete",1)==1&&ReviewedPick("verified-meo",1)==0,"legacy deck choice");
            foreach(var deck in db.decks){
                int cover=CoverCard(db.PlayIndex(deck.id),deck);
                Verify(db.Evidence(cover).Verified&&!prints.Pending(cover),"cover "+deck.id);
            }
            Verify(Array.TrueForAll(season.episodes,e=>db.Evidence(db.Id(e.card)).Verified),"story covers");
            Snap("first-home");
            yield return Press("ĐẤU TỰ DO");
            Verify(page==Place.Setup&&curatedMatch,"reviewed first free match");
            Snap("first-duel");
            Back();yield return Drawn;
            yield return Press(StockLabel);
            Verify(page==Place.Setup&&!curatedMatch,"stock shortcut");
            yield return Press("Xem từng lá");
            Snap("stock-marks");yield return Press("Quay lại");
            Back();yield return Drawn;
            var custom=profile.custom=db.decks[profile.home].Copy();
            custom.id="player";custom.name="Bộ đã chỉnh";
            profile.reduced=true;
            profile.first=0;seedForTest=981;
            yield return Drawn;
            Verify(!OpenVerified,"custom deck takes priority");Snap("home");
            yield return Press(FullArtLabel);
            Verify(page==Place.Setup&&curatedMatch,"shortcut");
            Snap("picks");
            int n=db.decks.Length,seen=0;
            foreach(var row in db.curated){
                Verify(db.PlayIndex(row.deck.id)==n&&db.PlayIndex(row.plan.id)==n,"lookup "+n);
                yield return Press("Chọn "+row.deck.name);
                Verify(pickHome==n-db.decks.Length,"home pick "+n);
                yield return Press("Xem từng lá");
                Verify(overlay==Overlay.Roster&&roster==row.deck&&!seeExtra,"main roster");
                foreach(bool extra in new[]{false,true}){
                    if(extra)yield return Press("Bộ phụ  ·",-1,true);
                    int count=0;
                    foreach(var (id,copies) in members){
                        Verify(!prints.Pending(id)&&!db.cards[id].original.held&&extra==db.cards[id].extra,"art "+id);
                        count+=copies;
                    }
                    seen+=count;
                    Verify(count==(extra?row.deck.extra.Length:40),"roster count");
                    Snap("roster-"+n+(extra?"-extra":""));
                    int first=members[0].id;
                    yield return Press("Đọc "+db.cards[first].original.code);
                    Verify(overlay==Overlay.Inspect&&inspectId==first,"inspect "+first);
                    yield return Press("Quay lại");
                    Verify(overlay==Overlay.Roster&&seeExtra==extra,"return to list");
                }
                Back();yield return Drawn;Verify(overlay==Overlay.None,"back from roster");
                n++;
            }
            yield return Press("Chi tiết chủ lực");Snap("seal");
            Verify(overlay==Overlay.Inspect&&inspectId==db.Id("X1"),"seal cover");
            yield return Press("Gốc meme");Snap("origin-seal");
            yield return Press("Mảnh X6");
            Verify(detailPiece==db.Id("X6")&&inspectId==db.Id("X1")&&seeSource,"sixth fragment");
            yield return Press("Mảnh X1");
            Verify(seeSource&&db.Evidence(inspectId).meme=="Ricardo Milos"&&db.Evidence(inspectId).Page.EndsWith("#X1"),"original meme");
            yield return Press("Về chi tiết lá");
            Verify(!seeSource&&overlay==Overlay.Inspect,"back from source");
            yield return Press("Quay lại");
            yield return Press("Bộ của máy");yield return Press("Chọn Đấu Đồ");Snap("away");
            yield return Press("Đổi hai bên");
            Verify(pickHome==2&&pickAway==3,"swap");
            yield return Press("Đổi hai bên");
            yield return Press("Linh thú  /",-1,true);
            Back();yield return Drawn;
            Verify(page==Place.Setup&&curatedMatch&&pickHome==3&&pickAway==2,"keep selection");
            yield return Press(StockLabel);yield return Press("Xem từng lá");
            Verify(roster==custom,"keep local deck");
            yield return Press("Quay lại");yield return Press(FullArtLabel);
            yield return Press("VÀO TRẬN");
            Verify(page==Place.Arena&&match.tape.decks[0].id=="verified-phong-an"&&
                match.tape.decks[1].id=="verified-dau-do"&&ActiveFile=="table","verified start");
            EndDeal();Snap("match");Hint();Do(picked);
            Verify(match.tape.moves.Length==1,"one legal play");
            Home();yield return Drawn;
            var restored=ReadProfile();
            Verify(restored.custom?.name==custom.name&&profile.custom==custom,"preserve edited deck");
            Verify(restored.preferVerified&&ReviewedPick(restored.verifiedHome,0)==3&&
                ReviewedPick(restored.verifiedAway,1)==2,"persist selected ids");
            yield return Press("Chọn trận mới");
            yield return Press(FullArtLabel);
            yield return Press("VÀO TRẬN");
            Verify(overlay==Overlay.ConfirmNew,"respect existing table");
            yield return Press("Quay lại");
            Back();yield return Drawn;
            yield return Press("TIẾP TỤC ĐẤU TỰ DO");
            Verify(episode<0&&Board.rev==1&&match.tape.decks[0].id=="verified-phong-an","resume");
            RestartMatch(false);
            Verify(Board.rev==0&&match.tape.decks[0].id=="verified-phong-an"&&
                match.tape.decks[1].id=="verified-dau-do","rematch");
            Home();StartGame(1,true);
            Verify(match.tape.decks[0].id==custom.id,"campaign honors custom deck");
            Home();OpenLibrary(false);yield return Drawn;
            libraryRoom.CheckFirstShelf();Snap("verified-shelf");
            libraryRoom.CheckQueries();
            yield return Drawn;
            yield return Press("Đã khớp  ",-1,true);
            libraryRoom.CheckVerified();
            Snap("matched");
            yield return Press("Đã khớp  ",-1,true);
            foreach(string key in new[]{"X1","VT9","AH-04","DD19"}){
                libraryRoom.InspectExample(db.Id(key));yield return Drawn;
                yield return Press("Gốc meme");Snap("source-"+key);
                if(key=="X1"){
                    yield return Press("Mảnh X3");Snap("source-X3");
                    Verify(libraryRoom.Showing(db.Id("X1")),"public strip keeps selection");
                }
                yield return Press("Về chi tiết lá");
                Verify(libraryRoom.Showing(db.Id(key)),"return to original card");
                Back();yield return Drawn;
            }
            // Source filtering belongs to the public demo only. The same
            // tape in a player recording must retain access to the full deck.
            Home();
            PlayClip(0);playingReplay=false;
            var replay=match;
            OpenPile(0,Zone.Extra);yield return Drawn;
            string missingName=db.Name(db.Id("BR-E6"));
            bool Listed()=>controls.Exists(control=>control.label==missingName);
            Verify(!showAllPrints&&!Listed(),"initial extra deck sample");
            Snap("shelf-extra");
            yield return Press("Đủ bộ  ·",-1,true);
            Verify(showAllPrints&&Listed(),"include cards awaiting art");
            Snap("shelf-stock");
            yield return Press(missingName);
            yield return Press("Gốc meme");
            Verify(seeSource&&inspectId==db.Id("BR-E6"),"source disclosure");
            yield return Press("Về chi tiết lá");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.Pile&&Listed(),"preserve source filter after inspection");
            yield return Press("Đã khớp  ·",-1,true);
            Verify(!Listed(),"restore filtered list");
            yield return Press("Quay lại");
            ExitReview();LoadReplay(replay);playingReplay=false;
            OpenPile(0,Zone.Extra);yield return Drawn;
            Verify(Listed()&&!controls.Exists(control=>control.label.StartsWith("Đủ bộ  ·")),"player recording unfiltered");
            ClosePopup();ExitReview();
            Debug.Log("Curated PASS • "+seen+" prints • "+clicks+" clicks");
        }
    }
}
