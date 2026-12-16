using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Reviewed choices are independent of the saved custom deck, the practice
        // collection and the campaign. A running match saves its exact deck IDs.
        bool curatedMatch,wardrobeFromSetup;
        int pickHome,pickAway=1;
        string StockLabel=>db.decks.Length+" bộ mẫu";
        string FullArtLabel=>db.curated.Length+" bộ đủ ảnh";

        bool OpenVerified=>profile.preferVerified&&profile.custom==null;
        int ReviewedPick(string id,int fallback)
        {
            int index=db.PlayIndex(id);
            return db.IsCurated(index)?index-db.decks.Length:Math.Min(fallback,db.curated.Length-1);
        }
        void RememberDecks()
        {
            profile.preferVerified=curatedMatch;
            if(curatedMatch){
                profile.verifiedHome=db.curated[pickHome].deck.id;
                profile.verifiedAway=db.curated[pickAway].deck.id;
            }
            SaveProfile();
        }
        // Show counts for copies, just as the adjacent main and extra totals do.
        Deck countedDeck;
        int countedArt;
        string countedLabel;
        bool countedComplete;
        void ReviewCount(Deck deck,Rect rect,bool alignRight)
        {
            if(countedDeck!=deck||countedArt!=prints.ArtRevision){
                countedArt=prints.ArtRevision;
                int personal=0;
                int Count(string[] zone){
                    int result=0;
                    foreach(string key in zone){
                        int id=db.Id(key);
                        if(prints.Matched(id))result++;
                        if(prints.PrivateArt(id))personal++;
                    }
                    return result;
                }
                countedDeck=deck;
                int matched=Count(deck.main)+Count(deck.extra),all=deck.main.Length+deck.extra.Length;
                countedLabel="Đã khớp "+matched+" / "+all+(personal>0?"  ·  "+personal+" ảnh riêng":" lá");
                countedComplete=matched==all;
            }
            var tint=countedComplete?Mint:Sun;
            if(alignRight)Right(rect,countedLabel,15,tint,Face.Bold,12);
            else Text(rect,countedLabel,15,tint,Face.Bold);
        }
        int CoverCard(int index,Deck deck)
        {
            if(db.IsCurated(index))return db.Id(db.curated[index-db.decks.Length].face);
            int fallback=-1;
            int Find(string[] keys){
                foreach(string key in keys){
                    int id=db.Id(key);
                    if(id<0||prints.Pending(id))continue;
                    if(prints.Matched(id))return id;
                    if(fallback<0)fallback=id;
                }
                return -1;
            }
            int found=Find(deck.extra);
            if(found<0)found=Find(deck.main);
            return found>=0?found:fallback>=0?fallback:db.Id(deck.main[0]);
        }

        void FullArtPicks()
        {
            int selected=settingsAway?pickAway:pickHome;
            var accent=settingsAway?Rose:Mint;
            for(int i=0;i<db.curated.Length;i++){
                var item=db.curated[i];
                var row=R(49,216+i*127,644,117);
                bool current=i==selected;
                Border(row,current?C(0x173b58):Hot(row)?C(0x24365e):Panel,current?accent:Thin,11,current?2:1);
                prints.Artwork(R(row.x+11,row.y+11,95,95),db.Id(item.face));
                Text(R(row.x+126,row.y+12,460,45),item.deck.name,27,current?Ivory:Mute,Face.Smash);
                Text(R(row.x+126,row.y+61,470,35),item.plan.theme+"    /    "+item.deck.main.Length+" chính    /    "+item.deck.extra.Length+" phụ",17,Pale,Face.Bold);
                if(current){
                    string who=pickAway==pickHome?"Cả hai":settingsAway?"Máy":"Bạn";
                    Box(R(row.xMax-110,row.y+17,91,36),accent,6);
                    Mid(R(row.xMax-110,row.y+17,91,36),who,16,Ink);
                }else if(i==(settingsAway?pickHome:pickAway)){
                    Right(R(row.xMax-166,row.y+17,143,36),settingsAway?"Bạn":"Máy",16,settingsAway?Mint:Rose);
                }
                if(Hit(row,"Chọn "+item.deck.name)){
                    if(settingsAway)pickAway=i;else pickHome=i;
                }
            }
            Box(R(49,737,644,99),C(0x101f40),11);
            Racing(71,765,13,Mint);
            Text(R(115,743,551,39),"Mỗi bản in gốc đều có ảnh và nguồn đối chiếu.",17,Ivory,Face.Bold);
            Text(R(71,785,608,35),"Mở “"+StockLabel+"” để tập chơi hoặc dùng bộ đã tự chỉnh.",16,Pale,Face.Plain,TextAnchor.MiddleLeft,false,14);
        }

        Deck roster;
        int rosterPage;
        readonly Dictionary<int,string> rosterLabels=new Dictionary<int,string>();
        float lastLabelScale;
        int lastLabelLanguage;
        bool seeExtra;
        const int RosterColumns=8,CardsPerSheet=RosterColumns*3;
        readonly List<(int id,int count)> members=new List<(int,int)>(40);
        // This is the deck list submitted before play. Never read or sort
        // the live draw pile. The rematch picker may already be editing a different deck.
        Deck currentRoomRecipe;
        Deck StartingList=>NetworkMatch?currentRoomRecipe:
            (match?.tape?.decks?.Length>0?match.tape.decks[0]:null);
        void ViewStartingList()
        {
            var list=StartingList;
            if(list!=null)OpenRoster(list);
        }
        void OpenRoster(Deck deck)
        {
            roster=deck;ReadMembers(false);Pop(Overlay.Roster);
        }
        void ReadMembers(bool extra)
        {
            seeExtra=extra;rosterPage=0;members.Clear();
            // Repeated IDs appear only once. Preserve first occurrence order, which
            // makes the printed counts comparable to the submitted recipe.
            foreach(string key in extra?roster.extra:roster.main){
                int id=db.Id(key);
                int at=members.FindIndex(m=>m.id==id);
                if(at<0)members.Add((id,1));
                else members[at]=(id,members[at].count+1);
            }
            if(page==Place.Arena)members.Sort((a,b)=>a.id.CompareTo(b.id));
        }
        string RosterCaption(int id)
        {
            if(Event.current.type!=EventType.Repaint)return "";
            if(lastLabelScale!=G.Scale||lastLabelLanguage!=DuelLanguage.Current){
                rosterLabels.Clear();lastLabelScale=G.Scale;lastLabelLanguage=DuelLanguage.Current;
            }
            if(rosterLabels.TryGetValue(id,out string cached))return cached;
            string name=db.Name(id);
            var text=TextStyle(12,Face.Bold,TextAnchor.MiddleLeft,true);
            var holder=new GUIContent(name);
            bool Fits(string candidate){
                holder.text=candidate;
                return text.CalcHeight(holder,155)<=36;
            }
            if(Fits(name))return rosterLabels[id]=name;
            int suffix=CollectionRoom.Subtitle(name);
            if(suffix>0){
                name=name.Substring(0,suffix).TrimEnd();
                if(Fits(name))return rosterLabels[id]=name;
            }
            var stops=CollectionRoom.LabelStops(name,out int count);
            int lo=0,hi=count-1;
            while(lo<hi){
                int mid=(lo+hi+1)/2;
                if(Fits(name.Substring(0,stops[mid]).TrimEnd()+"…"))lo=mid;
                else hi=mid-1;
            }
            return rosterLabels[id]=name.Substring(0,stops[lo]).TrimEnd()+"…";
        }
        void Roster()
        {
            Sheet(R(47,25,1506,849),roster.name,titleWidth:710);
            if(Tab(R(877,47,250,45),"Bộ chính  ·  "+roster.main.Length,!seeExtra))ReadMembers(false);
            if(Tab(R(1139,47,250,45),"Bộ phụ  ·  "+roster.extra.Length,seeExtra))ReadMembers(true);
            int pages=Math.Max(1,(members.Count+CardsPerSheet-1)/CardsPerSheet);
            rosterPage=Scroll(R(72,122,1456,662),rosterPage,pages);
            if(members.Count==0)Mid(R(132,300,1336,112),"Bộ này không dùng lá phụ.",25,Pale);
            bool flagged=false,personal=false;
            for(int n=0;n<CardsPerSheet;n++){
                int index=rosterPage*CardsPerSheet+n;
                if(index>=members.Count)break;
                var (id,count)=members[index];
                var entry=db.cards[id];
                var slot=R(81+181*(n%RosterColumns),130+215*(n/RosterColumns),171,206);
                bool hot=Hot(slot);
                var tone=entry.kind=="spell"?Mint:entry.kind=="trap"?Rose:entry.extra?Sky:Sun;
                Border(slot,hot?C(0x25446b):C(0x111f41),hot?Ivory:Thin,9,hot?2:1);
                prints.Artwork(R(slot.x+20,slot.y+10,130,130),id);
                Box(R(slot.x+6,slot.y+143,25,20),tone,4);
                Mid(R(slot.x+6,slot.y+143,25,20),"×"+count,13,Ink);
                Text(R(slot.x+35,slot.y+141,62,24),entry.Kind,12,tone,Face.Bold,TextAnchor.MiddleLeft,false,10);
                bool ok=prints.Matched(id);
                flagged|=!ok;
                bool local=prints.PrivateArt(id);
                personal|=local;
                Right(R(slot.x+98,slot.y+141,68,24),ok?entry.original.code:(local?"* ":"? ")+entry.original.code,12,ok?Pale:Sun,Face.Bold,10);
                Text(R(slot.x+8,slot.y+165,155,38),RosterCaption(id),14,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,12);
                if(Hit(slot,"Đọc "+entry.original.code)){Inspect(id);return;}
            }
            string help=personal?"*  Ảnh riêng     /     ?  Chờ đối chiếu     /     Bấm vào lá để xem nguồn.":flagged?"?  Cần xem lại nguồn hoặc ảnh. Bấm vào lá để đọc Gốc meme.":"Bấm vào ảnh để xem toàn bộ lá.";
            if(page==Place.Arena)Text(R(80,789,842,55),"Danh sách khi vào trận, không theo thứ tự rút.",18,Mint,Face.Bold,TextAnchor.MiddleLeft,true,14);
            else Text(R(80,789,842,55),members.Count+" mã khác nhau    /    "+help,17,flagged?Sun:Pale,Face.Bold);
            if(pages>1)rosterPage=G.Page(R(948,791,225,50),rosterPage,pages);
            if(Button(R(1220,791,292,50),"Quay lại",Mint,true,18))ClosePopup();
        }
    }
}
