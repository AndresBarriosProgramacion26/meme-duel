using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // One entry per physical card. A single spell may have hundreds of
        // material/stance/placement combinations. Never count those as effects.
        readonly struct ReadyCard
        {
            public readonly Zone zone;
            public readonly int index,action;
            public ReadyCard(Zone zone,int index,int action){this.zone=zone;this.index=index;this.action=action;}
        }
        readonly List<ReadyCard> activations=new List<ReadyCard>();
        Board choicesOf;
        bool actionWindow;
        int readyPage;
        bool playableCard,attackAvailable;
        const float RailX=1296,RailW=285;
        bool ShowDestinations=>choosingTarget||isHint;
        void RefreshChoices()
        {
            if(choicesOf==Board&&actionWindow==human)return;
            choicesOf=Board;actionWindow=human;
            activations.Clear();readyPage=0;playableCard=attackAvailable=false;
            if(!human)return;
            for(int i=0;i<Board.actions.Length;i++){
                var m=Board.actions[i];
                Zone z=Source(m);
                if(z==Zone.None)continue;
                playableCard=true;
                int n=m.from;
                switch(m.verb){
                    case "attack":attackAvailable=true;continue;
                    case "ritual":case "merge":
                        if(m.via<0)continue;
                        z=m.reserve?Zone.Back:Zone.Hand;n=m.via;break;
                    case "cast":case "open":case "trigger":case "hand":case "detach":break;
                    default:continue;
                }
                if(!HasEffect(z,n))activations.Add(new ReadyCard(z,n,i));
            }
        }
        bool HasEffect(Zone zone,int index)
        {
            foreach(var card in activations)if(card.zone==zone&&card.index==index)return true;
            return false;
        }
        static void ReadyMark(float x,float y)
        {
            // A visible action is distinct from a legal Set or Normal Summon.
            Border(R(x-14,y-14,28,28),C(0x061b30),Mint,8,2);
            Line(x+3,y-8,x-5,y+1,Mint,3);
            Line(x-6,y+1,x+6,y-1,Mint,3);
            Line(x+5,y-1,x-3,y+8,Mint,3);
        }
        bool ChainOpen=>Board.chain.Length>0;
        string Unavailable()
        {
            if(!human)return "Chờ tới lượt của bạn.";
            if(Board.sides[0].locked&&selectedId>=0&&db.cards[selectedId].kind=="trap")return "Bẫy đang bị khóa";
            if(ChainOpen)return "Chỉ có thể đáp trả trong chuỗi này.";
            if(Board.phase=="discard")return "Chọn lá khác để bỏ.";
            if(Board.pendulum)return "Chỉ có thể gọi quái phù hợp với hai thang.";
            var side=Board.sides[0];
            if(selectedZone==Zone.Unit&&Board.phase=="battle"){
                var unit=side.units[selectedIndex];
                if(unit.guard)return "Thế thủ không thể tấn công.";
                if(unit.frozen)return "Quái đang bị giữ, chưa thể tấn công.";
                if(unit.used)return "Hết lượt tấn công của quái này.";
            }
            if(selectedZone==Zone.Hand){
                if(Board.phase=="battle")return "Đợi Chính 2 để ra bài.";
                var card=db.cards[selectedId];
                if(card.kind=="monster"&&card.style!="ritual"){
                    if(side.normal<=0)return "Bạn đã hết lượt gọi thường.";
                    int units=0,main=0;
                    for(int i=0;i<side.units.Length;i++)if(side.units[i].id!=-2){units++;if(i<5)main++;}
                    if(card.level>=7&&units<2)return "Cần 2 quái để hiến tế.";
                    if(card.level>=5&&units<1)return "Cần 1 quái để hiến tế.";
                    if(card.level<5&&main==5)return "Cả 5 ô quái của bạn đều đã có bài.";
                }else if(card.kind!="monster"&&card.style!="field"&&!Array.Exists(side.supports,s=>s.id==-2))
                    return "Cần ô trống ở hàng sau.";
            }
            return "Lá này chưa dùng được trong pha hiện tại.";
        }
        string StepAdvice()
        {
            if(!human)return "Đây là lúc đối thủ chọn nước. Bạn vẫn có thể đọc lá ngửa.";
            if(Board.phase=="discard")return "Chọn từng lá để bỏ xuống mộ. Bạn được giữ tối đa 6 lá.";
            if(Board.pendulum)return "Chỉ có thể gọi quái phù hợp với hai thang.";
            if(Board.phase=="battle"){
                if(attackAvailable&&Array.Exists(Board.sides[1].units,u=>u.id>=0&&!u.hidden&&!u.muted&&db.cards[u.id].skill=="Guard"))
                    return "Quái bảo vệ đang chặn các mục tiêu khác.";
                if(!attackAvailable)return "Không còn đòn tấn công. Sang Chính 2 hoặc kết thúc lượt.";
                int attack=Verb("attack");
                return attack>=0&&Board.actions[attack].to<0?"Bấm quái hoặc kéo đến linh thú đối thủ để đánh trực tiếp.":
                    "Bấm quái rồi chọn Tấn công. Hoặc kéo thẳng đến mục tiêu.";
            }
            if(!playableCard)return "Không còn nước ra bài. Chuyển pha để đi tiếp.";
            if(Board.turn==1&&Board.sides[0].normal>0)return "Lượt đầu chưa được tấn công. Hãy gọi quái hoặc úp bẫy.";
            return "Bấm lá rồi chọn lệnh ngay phía trên. Bạn cũng có thể kéo thả.";
        }
        bool showFieldTip;
        bool TipsExpanded=>showFieldTip||Board.pendulum||Board.phase=="discard";
        float CoachHeight=>TipsExpanded?308:57;
        void ContextTips()
        {
            if(!profile.coach&&!Board.pendulum&&Board.phase!="discard")return;
            string title=!human?PhaseWait:Board.pendulum?PendulumWindow():Board.phase=="discard"?"Dọn tay":
                Board.phase=="battle"&&attackAvailable?"Chọn quái":playableCard?"Chọn một lá sáng":"Đến lượt bạn";
            if(!TipsExpanded){
                var panel=R(18,82,284,54);
                Border(panel,Hot(panel)?Card:Fade,Thin,9);
                Box(R(30,99,4,20),Mint,2);
                Text(R(44,86,207,46),title,18,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,13);
                Mid(R(252,89,39,38),"?",21,Mint,Face.Bold);
                if(Hit(panel,"Cách chơi"))showFieldTip=true;
                return;
            }
            Border(R(18,82,284,243),C(0x08122d,.97f),Thin,12);
            Racing(38,101,12,Mint);
            if(showFieldTip&&!Board.pendulum&&Board.phase!="discard"&&Button(R(250,91,41,34),"×",null,true,18))showFieldTip=false;
            Text(R(35,129,250,44),title,23,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,16);
            Para(R(35,182,250,119),StepAdvice(),18,Pale,Face.Plain,15);
            if(Button(R(18,339,284,46),"Cách chơi",null,true,17))Pop(Overlay.Help);
        }
        void PhaseButtons()
        {
            const float x=RailX,w=RailW;
            var tint=ChainOpen&&human?Sun:OwnerInk(Board.active);
            Border(R(x,367,w,77),C(0x080f2b,.98f),Thin,12);
            Text(R(x+15,373,w-29,24),"LƯỢT "+Board.turn+"    /    "+(Board.active==0?"BẠN":"ĐỐI THỦ"),15,tint,Face.Bold);
            Text(R(x+14,396,w-28,35),ChainOpen?(human&&activations.Count>0?"Bạn có thể đáp trả":"Đang nối chuỗi"):Phase(Board.phase),24,Ivory,Face.Smash,TextAnchor.MiddleLeft,false,16);
            int at=Board.phase=="main"?0:Board.phase=="battle"?1:Board.phase=="encore"?2:3;
            for(int j=0;j<4;j++)Box(R(x+14+65*j,433,60,4),j<=at?tint:Thin,2);
            if(canPlay&&isHint&&picked>=0)DrawSuggestion();
            else if(canPlay&&choosingTarget)DrawTargetChoices();
            else if(CommandsInRail){ /* Keep the dock free of overlapping controls. */ }
            else if(canPlay&&ChainOpen)ActivationList(true);
            else if(canPlay&&hasChoice)ExplainSelection();
            else if(canPlay&&activations.Count>0)ActivationList(false);
            else if(Board.phase=="discard"&&human)
                RailInfo("Dọn tay","Bỏ "+Math.Max(1,Board.sides[0].hand.Length-6)+" lá",Sun);
            else if(!canPlay){
                var why=stage.Busy&&!profile.reduced?"PHÍM CÁCH ĐỂ BỎ QUA":!human?PhaseWait:"";
                if(why.Length>0)Mid(R(x,459,w,50),why,16,Pale,Face.Bold,12);
            }else if(Board.phase=="main"||Board.phase=="encore"){
                var remaining=Board.sides[0].normal;
                string msg=remaining>0?"Còn "+remaining+" lần gọi thường":"Đã dùng lượt gọi thường";
                Border(R(x,459,w,54),Panel,Thin,9);
                Mid(R(x+8,461,w-16,49),msg,17,remaining>0?Mint:Pale,Face.Bold,13);
            }
            if(page!=Place.Arena||Board!=choicesOf)return;
            if(human&&!choosingTarget&&!isHint){
                int go=Verb("battle"),end=Verb("end");
                if(go<0)go=Verb("encore");
                if(go<0)go=Verb("pass");
                if(go<0)go=Verb("stoppendulum");
                if(go>=0&&Button(R(x,end>=0?652:709,w,46),VerbLabel(go),ChainOpen||hasChoice?(Color?)null:Mint,canPlay,17,true)){
                    Do(go);return;
                }
                if(end>=0&&Button(R(x,709,w,46),"Kết thúc lượt",!playableCard&&go<0?Mint:(Color?)null,canPlay,17,true)){
                    AskEnd(end);return;
                }
            }
            if(Button(R(x,770,w,48),"Gợi ý nước đi   [H]",null,canPlay&&!choosingTarget,16)){Hint();return;}
            if(Button(R(x,831,138,46),"Bộ phụ",Usable(Zone.Extra,-1)&&!choosingTarget?Mint:(Color?)null,true,16))OpenPile(0,Zone.Extra);
            if(Button(R(x+147,831,138,46),"Khu loại",null,true,16))OpenPile(0,Zone.Out);
        }
        void RailInfo(string title,string desc,Color accent)
        {
            const float x=RailX,w=RailW;
            Border(R(x,456,w,178),Panel,Thin,11);
            Text(R(x+15,465,w-30,35),title,19,accent,Face.Bold,TextAnchor.MiddleLeft,false,14);
            Para(R(x+15,510,w-30,111),desc,17,Ivory,Face.Plain,14);
        }
        void ExplainSelection()
        {
            if(picked<0){
                RailInfo("Chưa thể ra bài",Unavailable(),Sun);
                return;
            }
            if(methods.Count==1&&Board.actions[picked].verb=="set"){
                RailInfo("Chỉ có thể úp",db.cards[selectedId].kind=="trap"?"Bạn có thể lật bẫy khi đủ điều kiện.":"Bấm để tự xếp. Kéo lá hoặc kéo nút lệnh nếu muốn chọn ô.",Mint);
            }else if(NeedsPayment(Board.actions[picked])){
                RailInfo("Cần nguyên liệu",Cost(picked),Sun);
                if(selectedId!=packet.source[picked])Text(R(RailX+16,578,RailW-32,43),db.Name(packet.source[picked]),17,Mint,Face.Bold,TextAnchor.MiddleLeft,true,14);
            }else if(profile.coach)RailInfo("Chọn lệnh cạnh lá",
                RoutinePosition(picked)?"Bấm để tự xếp. Kéo lá hoặc kéo nút lệnh nếu muốn chọn ô.":
                "Bấm lệnh cạnh lá. Chuột phải để đọc kỹ.",Mint);
        }
        void ActivationList(bool response)
        {
            const float x=RailX,w=RailW;
            const int rows=2;
            int pages=Math.Max(1,(activations.Count+rows-1)/rows);
            var key=response?Sun:Mint;
            var panel=R(x,455,w,response?242:activations.Count>1?184:118);
            Border(panel,C(0x07122e,.985f),key,11,1);
            readyPage=Scroll(panel,readyPage,pages);
            Text(R(x+13,461,w-(pages>1?142:56),32),response?"ĐÁP TRẢ NGAY":"CÓ THỂ KÍCH HOẠT",15,key,Face.Bold,TextAnchor.MiddleLeft,false,12);
            if(pages>1)readyPage=G.Page(R(x+w-123,460,116,34),readyPage,pages);
            else Right(R(x+w-48,461,34,31),activations.Count.ToString(),20,key,Face.Count);
            if(response){
                float split=activations.Count>1?630:568;
                Box(R(x+12,split,w-24,1),Thin);
                Text(R(x+14,split+5,w-28,panel.yMax-split-11),OpeningAction(),16,
                    Ivory,Face.Plain,TextAnchor.MiddleLeft,true,12);
            }
            for(int j=0;j<rows;j++){
                int n=readyPage*rows+j;
                if(n>=activations.Count)break;
                var card=activations[n];
                int id=At(card.zone,0,card.index);
                if(id<0)continue;
                var row=R(x+9,500+j*65,w-18,59);
                bool selected=selectedSide==0&&selectedZone==card.zone&&selectedIndex==card.index;
                Border(row,selected?C(0x214059):Hot(row)?Card:C(0x132044),selected||Hot(row)?key:Thin,7,selected?2:1);
                prints.DrawFace(R(row.x+8,row.y+6,29,47),id,3);
                Text(R(row.x+46,row.y+1,row.width-66,33),db.Name(id),17,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,11);
                string origin=card.zone==Zone.Hand?"Từ tay":"Từ sân";
                string sub=Board.actions[card.action].verb=="detach"?
                    DuelLanguage.Exact("Tháo 1 nguyên liệu")+" · "+DuelLanguage.Display(UnitLabel(card.index)):
                    DuelLanguage.Exact(origin)+" "+(card.index+1);
                string fee=LifeCost(card.action);
                if(fee.Length>0)sub+="  ·  "+DuelLanguage.Display(fee);
                Text(R(row.x+46,row.y+30,row.width-66,23),sub,14,fee.Length>0?Sun:key,Face.Bold,TextAnchor.MiddleLeft,false,12,true);
                Chevron(new Vector2(row.xMax-14,row.center.y),1,key,5);
                if(Hit(row,"ready/"+n)){
                    SelectCommand(card.zone,card.index,card.action);
                    return;
                }
                if(Hit(row,null,true,1)){Inspect(id);return;}
                if(Hot(row))PointAtCard(id,card.zone==Zone.Unit?card.index:-1,0);
            }
        }
        void DrawSuggestion()
        {
            const float x=RailX,w=RailW;
            Border(R(x,456,w,296),Panel,Sun,11);
            Text(R(x+16,465,199,33),"Nước gợi ý",19,Sun,Face.Bold);
            if(Button(R(x+w-50,463,40,38),"×",null,true,21)){GUIReset();return;}
            string why=string.IsNullOrEmpty(reasonHint)?(selectedId>=0?db.Name(selectedId):VerbLabel(picked)):reasonHint;
            Para(R(x+16,507,w-32,112),why,17,Ivory,Face.Plain,13);
            var m=Board.actions[picked];
            string note=NeedsPayment(m)?Cost(picked):Aim(picked)!=Target.None?TargetText(picked):"";
            string fee=LifeCost(picked);
            if(fee.Length>0)note=DuelLanguage.Display(fee)+(note.Length>0?" · "+DuelLanguage.Display(note):"");
            if(!string.IsNullOrEmpty(note))Text(R(x+16,618,w-32,47),note,16,Mint,Face.Bold,TextAnchor.MiddleLeft,true,12);
            Mid(R(x+12,664,w-24,24),"Enter để xác nhận",14,Pale);
            if(Button(R(x+11,693,w-22,48),VerbLabel(picked),Sun,canPlay,17,true))ChooseAction(moveGroup);
        }
        void DrawTargetChoices()
        {
            const float x=RailX,w=RailW;
            var list=Targets();
            int pages=(list.Count+2)/3;
            Border(R(x,456,w,294),Panel,Sun,11);
            Text(R(x+14,463,w-(pages>1?142:28),35),"Chọn mục tiêu",18,Sun,Face.Bold,TextAnchor.MiddleLeft,false,13);
            if(pages>1){
                targetPage=Scroll(R(x,456,w,294),targetPage,pages);
                targetPage=G.Page(R(x+w-127,461,119,38),targetPage,pages);
            }
            string fee=LifeCost(picked);
            if(fee.Length>0)Text(R(x+14,500,w-28,24),fee,16,Sun,Face.Bold);
            float offset=fee.Length>0?23:0;
            Text(R(x+14,502+offset,w-28,57-offset),TargetInstruction(),16,Ivory,Face.Plain,TextAnchor.MiddleLeft,true,12);
            for(int j=0;j<3;j++){
                int n=targetPage*3+j;
                if(n>=list.Count)break;
                int action=list[n];
                var row=R(x+10,565+45*j,w-20,39);
                if(Hot(row))PointAtTarget(action);
                if(Button(row,TargetText(action),action==picked?(Color?)Sun:null,canPlay,15)){
                    Do(action);return;
                }
            }
            if(Button(R(x+10,702,w-20,40),"Đổi lệnh",null,true,16))StopTargeting();
        }
    }
}
