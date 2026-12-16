using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Each row references an already legal move. Filtering costs changes the
        // proposed payment. A drop reserves its target until the cost is confirmed.
        readonly List<int> materialOptions=new List<int>(),ingredients=new List<int>();
        int selectedPayment,optionPage,ingredientPage,chainPage;
        ulong requiredCards;
        const int GroupsPerPage=6,FiltersPerPage=7;
        void OpenPayments()
        {
            if(!canPlay||picked<0||methods.Count==0)return;
            requiredCards=0;selectedPayment=paymentIndex;ingredientPage=0;
            Refilter();
            Pop(Overlay.Materials);
        }
        void Refilter()
        {
            materialOptions.Clear();ingredients.Clear();
            var m=methods[moveGroup];
            ulong available=0;
            for(int j=0;j<m.payment.Count;j++){
                if(WaitingForPayment&&!m.payment[j].Exists(action=>SameDrop(action,payDestination)))continue;
                ulong mask=Board.actions[m.payment[j][0]].material;
                if((mask&requiredCards)!=requiredCards)continue;
                materialOptions.Add(j);available|=mask;
            }
            for(int bit=0;bit<64;bit++)if((available&(1UL<<bit))!=0)ingredients.Add(bit);
            if(!materialOptions.Contains(selectedPayment))selectedPayment=materialOptions[0];
            optionPage=materialOptions.IndexOf(selectedPayment)/GroupsPerPage;
            ingredientPage=Math.Min(Math.Max(0,(ingredients.Count-1)/FiltersPerPage),ingredientPage);
        }
        void ToggleIngredient(int n)
        {
            requiredCards^=1UL<<n;
            Refilter();
        }
        int IngredientId(int n)=>n<7?Board.sides[0].units[n].id:Board.sides[0].hand[n-7];
        void Payments()
        {
            var m=methods[moveGroup];
            int proposal=PaymentTarget(selectedPayment);
            var a=Board.actions[proposal];
            int id=packet.source[proposal];
            var print=db.cards[id];
            Sheet(R(76,55,1448,790),"CHỌN NGUYÊN LIỆU");
            Right(R(853,79,525,40),materialOptions.Count+" / "+m.payment.Count+" nhóm hợp lệ",17,Mint);
            var preview=R(118,172,302,486);
            prints.DrawFace(preview,id,14);
            if(Hit(preview,"Lá được gọi")){Inspect(id);return;}
            string summoned=print.Name+(ViaSelected(a)?"  #"+(a.from+1):"");
            Text(R(122,670,299,57),summoned,23,Ivory,Face.Smash,TextAnchor.MiddleLeft,true,14);
            Text(R(122,737,300,73),VerbLabel(proposal)+"   /   "+TargetText(proposal),17,Sun,Face.Bold,TextAnchor.UpperLeft,true,13);
            Box(R(452,166,1,641),Thin);
            var cards=new List<(int id,string label)>();
            if(a.via>=0)cards.Add((packet.via[proposal],ViaSite(a)));
            if(a.a>=0&&a.verb=="special")cards.Add((Board.sides[0].grave[a.a],"Mộ "+(a.a+1)));
            for(int i=0;i<64;i++)if((a.material&(1UL<<i))!=0)
                cards.Add((IngredientId(i),CostSite(i)));
            Text(R(487,161,452,36),"NHÓM "+(selectedPayment+1)+"     /     "+cards.Count+" LÁ",17,Mint,Face.Bold);
            Right(R(909,161,554,36),"Bấm vào từng lá để đọc hiệu ứng",15,Pale);
            float step=Math.Min(192,997f/Math.Max(cards.Count,1));
            float tall=Math.Min(170,(step-11)*Prints.FaceH/Prints.FaceW);
            for(int i=0;i<cards.Count;i++){
                var info=cards[i];
                float x=493+step*i;
                float w=tall*Prints.FaceW/Prints.FaceH;
                var rect=R(x+step*.5f-w*.5f,209+(170-tall)*.5f,w,tall);
                prints.DrawFace(rect,info.id,7);
                if(Hit(rect,"Đọc "+info.label)){Inspect(info.id);return;}
                Mid(R(x,386,step-2,26),info.label,15,Sun,Face.Bold,11);
                Text(R(x+3,417,step-8,47),db.Name(info.id),14,Ivory,Face.Bold,TextAnchor.UpperCenter,true,10);
            }
            Box(R(488,471,981,1),Thin);
            if(ingredients.Count>0){
                Text(R(489,483,570,39),"Bắt buộc dùng lá ở vị trí đã chọn",17,Ivory,Face.Bold);
                if(Button(R(1098,483,137,36),"Bỏ chọn",null,requiredCards!=0,14)){
                    requiredCards=0;Refilter();return;
                }
                if(ingredients.Count>FiltersPerPage)
                    ingredientPage=G.Page(R(1250,482,215,37),ingredientPage,(ingredients.Count+FiltersPerPage-1)/FiltersPerPage);
                for(int i=0;i<FiltersPerPage;i++){
                    int j=ingredientPage*FiltersPerPage+i;
                    if(j>=ingredients.Count)break;
                    int n=ingredients[j];
                    bool on=(requiredCards&(1UL<<n))!=0;
                    if(Button(R(489+i*141,531,132,39),CostSite(n),on?Sun:(Color?)null,true,14)){
                        ToggleIngredient(n);return;
                    }
                }
            }else{
                Text(R(491,487,949,74),"Chọn nhóm bên dưới để xem lá sẽ rời mộ hoặc phép dùng để triệu hồi.",
                     17,Ivory,Face.Bold,TextAnchor.MiddleLeft,true,14);
            }
            Text(R(487,590,652,36),"Đổi nhóm để xem trước chi phí",17,Mint,Face.Bold);
            int pages=Math.Max(1,(materialOptions.Count+GroupsPerPage-1)/GroupsPerPage);
            if(pages>1){
                optionPage=G.Page(R(1230,583,238,42),optionPage,pages);
                optionPage=Scroll(R(484,582,985,138),optionPage,pages);
            }
            for(int i=0;i<GroupsPerPage;i++){
                int j=optionPage*GroupsPerPage+i;
                if(j>=materialOptions.Count)break;
                int n=materialOptions[j];
                var r=R(489+i%3*329,636+i/3*46,319,40);
                var text=(n+1)+"  /  "+Cost(PaymentTarget(n));
                if(Button(r,text,n==selectedPayment?Mint:(Color?)null,true,14))selectedPayment=n;
            }
            if(Button(R(490,751,207,54),"Quay lại")){ClosePopup();return;}
            Text(R(721,741,380,73),WaitingForPayment?"Xác nhận nhóm này sẽ trả chi phí và ra bài ở ô vừa thả.":
                paymentCommand?(NeedsPosition(proposal,m.payment[selectedPayment].Count)&&!(isHint&&proposal==picked)?"Chọn nhóm này rồi chọn vị trí trên bàn.":"Xác nhận nhóm này để ra bài."):
                "Bạn vẫn có thể đổi ô trên bàn trước khi xác nhận.",15,Pale,Face.Plain,TextAnchor.MiddleLeft,true,13);
            if(Button(R(1111,748,359,61),"DÙNG NHÓM NÀY",Sun,true,19,true)){
                if(WaitingForPayment){
                    int index=PaymentTarget(selectedPayment);
                    if(!SameDrop(index,payDestination))return;
                    ClosePopup();
                    if(index>=0)Do(index);
                }else{
                    bool submit=paymentCommand;
                    SetPayment(selectedPayment);ClosePopup();
                    if(submit)FinishCommand();
                }
            }
        }
        string OpeningAction()
        {
            if(Board.chain.Length==0)return "";
            var root=Board.chain[0];
            string actor=root.side==0?"Bạn":"Đối thủ";
            if(root.verb=="attack"){
                var unit=Board.sides[root.side].units[root.from];
                string from=UnitLabel(root.from);
                if(root.to<0)return actor+" đánh trực tiếp từ "+from.ToLowerInvariant()+" với "+unit.atk+" công.";
                var target=Board.sides[1-root.side].units[root.to];
                return from+"   →   "+UnitLabel(root.to)+"\n"+db.Name(target.id)+"   /   "+(target.hidden?"Úp":target.guard?"Thủ "+target.def:"Công "+target.atk);
            }
            if(root.verb=="merge"||root.verb=="ritual"){
                string kind=root.verb=="merge"?"Dung hợp":"Nghi lễ";
                // Only the enabling spell has been revealed while a reply is possible.
                return actor+" dùng phép "+kind+"\n"+db.Name(root.id);
            }
            if(root.verb=="cast"||root.verb=="open"){
                string description=actor+" dùng "+db.Name(root.id);
                int j=root.to;
                if(j<0||root.target<0||root.target>1)return description+".";
                string owner=root.target==0?"Bạn":"Địch";
                var side=Board.sides[root.target];
                string target;
                switch(db.cards[root.id].aim){
                    case "Trap":
                        target=owner+" • "+(j==5?"Phép sân":"Hỗ trợ "+(j+1));
                        break;
                    case "Friend":case "AllyCost":case "Change":case "Foe":case "WeakFoe":
                        target=owner+" • "+UnitLabel(j)+" • "+db.Name(side.units[j].id);
                        break;
                    case "Small":case "Fallen":case "Support":
                        target=owner+" • Mộ "+(j+1)+" • "+db.Name(side.grave[j]);
                        break;
                    default:return description+".";
                }
                return description+"\n→ "+target;
            }
            return actor+" chuẩn bị gọi "+db.Name(root.id)+(root.to<0?".":"\n→ "+UnitLabel(root.to));
        }
        void DrawThreat()
        {
            if(Board.chain.Length==0||stage.Busy)return;
            var action=Board.chain[0];
            if(action.verb!="attack"||action.from<0)return;
            var a=stage.Bounds(stage.Find(Zone.Unit,action.side,action.from)).center;
            var b=action.to<0?stage.DefendedUI(1-action.side):
                stage.Bounds(stage.Find(Zone.Unit,1-action.side,action.to)).center;
            var u=(b-a).normalized;
            var n=new Vector2(-u.y,u.x);
            var start=a+u*44;var end=b-u*(action.to<0?16:46);
            if(Vector2.Dot(end-start,u)<12)return;
            Line(start.x,start.y,end.x,end.y,Alpha(Ink,.91f),9);
            Line(start.x,start.y,end.x,end.y,Team(action.side),4);
            for(int j=-1;j<=1;j+=2){
                var v=end-u*15+j*n*11;
                Line(end.x,end.y,v.x,v.y,Sun,5);
            }
        }
        void ChainSheet()
        {
            Sheet(R(141,67,1318,762),"CHUỖI ĐÁP TRẢ");
            var chain=Board.chain;
            Text(R(190,172,759,71),OpeningAction(),20,Sun,Face.Bold,TextAnchor.MiddleLeft,true,15);
            Right(R(941,178,457,55),"Mắt xích cuối được xử lý trước",17,Pale);
            for(int i=0;i<5;i++){
                int j=chainPage*5+i;
                if(j>=chain.Length)break;
                var link=chain[j];float x=186+i*254;
                var color=Team(link.side);
                var rect=R(x+5,277,197,317);
                if(Hot(rect))Box(Inset(rect,-5),color,11);
                prints.DrawFace(rect,link.id,9);
                Mid(R(x-4,609,217,36),(j+1)+"   /   "+(link.side==0?"BẠN":"ĐỐI THỦ"),17,color);
                Text(R(x-4,651,217,69),db.Name(link.id),19,Ivory,Face.Bold,TextAnchor.UpperCenter,true,13);
                if(Hit(rect,"Mắt xích "+(j+1))){Inspect(link.id);return;}
            }
            chainPage=G.Page(R(190,745,221,45),chainPage,(chain.Length+4)/5);
            Text(R(460,741,443,49),"Chọn một lá để đọc kỹ hiệu ứng.",16,Mute);
            if(Button(R(1073,736,324,55),"Về bàn đấu",Mint))ClosePopup();
        }
    }
}
