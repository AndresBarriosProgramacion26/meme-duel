using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        const int RecordLimit=12, PerPage=6;
        readonly List<MatchFile> recorded=new List<MatchFile>();
        int recordPage,invalidRecords;
        bool inShelf;

        static string RecordingKey(int i)=>"replay-"+(i+1).ToString("00");
        bool SaveRecording()
        {
            if(match.closedUtc==0){
                match.closedUtc=DateTime.UtcNow.Ticks;
                match.outcome=Board.winner;
                match.turns=Board.turn;
                match.result=Board.reason;
            }
            int slot=-1;
            long oldest=long.MaxValue;
            for(int i=0;i<RecordLimit;i++){
                var file=RecordingKey(i);
                if(!Journal.Has(file)){slot=i;break;}
                try{
                    var old=Journal.Read<MatchFile>(file);
                    if(old==null){slot=i;break;}
                    if(old.closedUtc==match.closedUtc)return true;
                    if(old.closedUtc<oldest){oldest=old.closedUtc;slot=i;}
                }catch(Exception){
                    // Leave a damaged file intact. Other slots and "last" are independent.
                    continue;
                }
            }
            if(slot<0)return false;
            Journal.Store(RecordingKey(slot),match);
            return true;
        }
        void RefreshRecordings()
        {
            recorded.Clear();invalidRecords=recordPage=0;
            for(int i=0;i<RecordLimit;i++){
                var file=RecordingKey(i);
                if(!Journal.Has(file))continue;
                try{
                    var item=Journal.Read<MatchFile>(file);
                    if(item?.tape?.moves==null||!item.KnownCompanions||item.closedUtc<=0||item.closedUtc>DateTime.MaxValue.Ticks||
                        item.outcome< -1||item.outcome>1)throw new FormatException("replay");
                    recorded.Add(item);
                }catch(Exception){invalidRecords++;}
            }
            recorded.Sort((a,b)=>b.closedUtc.CompareTo(a.closedUtc));
            inShelf=true;
        }
        void Recordings()
        {
            if(!inShelf)RefreshRecordings();
            int total=recorded.Count;
            int pages=Math.Max(1,(total+PerPage-1)/PerPage);
            if(total==0){
                Border(R(54,210,1492,442),Panel,Thin,16);
                Picture(R(731,279,138,138),Tile("mark"));
                Mid(R(183,464,1234,69),"Chưa có ván nào trong tủ",37,Ivory,Face.Smash);
                Mid(R(147,534,1306,49),"Chơi xong một ván để xem lại từng nước đi ở đây.",20,Pale);
            }else{
                for(int i=0;i<PerPage;i++){
                    int n=recordPage*PerPage+i;
                    if(n>=total)break;
                    var m=recorded[n];
                    var y=210+i*86;
                    var r=R(54,y,1492,78);
                    Color tint=m.outcome==0?Mint:m.outcome==1?Rose:Sun;
                    Border(r,Hot(r)?C(0x1c305b):Panel,Hot(r)?tint:Thin,12);
                    Box(R(69,y+13,5,52),tint,2);
                    Mid(R(85,y+10,99,57),m.outcome==0?"Thắng":m.outcome==1?"Thua":"Hòa",22,tint,Face.Smash);
                    string when=new DateTime(m.closedUtc,DateTimeKind.Utc).ToLocalTime().ToString("dd/MM   HH:mm");
                    Text(R(206,y+5,198,34),when,17,Ivory,Face.Bold);
                    Text(R(206,y+37,196,33),m.episode>=0?"Câu chuyện  /  "+(m.episode+1):string.IsNullOrEmpty(m.practice)?"Đấu tự do":"Tập mở màn",15,Pale);
                    Text(R(422,y+6,660,34),m.home+"   /   "+m.away,20,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,14);
                    Text(R(422,y+39,660,29),m.result,15,Pale,Face.Plain,TextAnchor.MiddleLeft,false,12);
                    Right(R(1090,y+7,176,33),m.turns+" lượt",18,Ivory);
                    Right(R(1090,y+37,176,32),m.tape.moves.Length+" nước",15,Pale);
                    Mid(R(1313,y+13,153,52),"Phát lại",19,tint);
                    Chevron(new Vector2(1501,y+39),1,tint);
                    if(Hit(r,"Ván "+(n+1))){
                        try{LoadReplay(m);}catch(Exception ex){Tell("Không phát được ván. "+ex.Message);}
                        return;
                    }
                }
            }
            recordPage=G.Page(R(55,760,258,55),recordPage,pages);
            recordPage=G.Scroll(R(54,210,1492,513),recordPage,pages);
            string note="Giữ "+RecordLimit+" ván gần nhất trên máy. Tủ đầy sẽ thay ván cũ nhất.";
            if(invalidRecords>0)note+=" Có "+invalidRecords+" tệp chưa đọc được.";
            Text(R(354,745,771,83),note,17,Pale,Face.Plain,TextAnchor.MiddleLeft,true,14);
            if(Button(R(1146,751,400,64),"Đấu tự do",Mint,true,21,true))GoSetup(OpenVerified);
        }
    }
}
