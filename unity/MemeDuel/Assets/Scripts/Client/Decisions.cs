using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    // A control never fabricates an action. Group equivalent destinations without losing which
    // physical card, stance, cost, combination or follow-up the Rust engine actually offered.
    internal sealed partial class DuelClient
    {
        enum Target { Empty, Support, Unit, Hand, Grave, Ground, Overlay, Direct, None }
        sealed class Method
        {
            public readonly List<int> choices=new List<int>();
            public readonly List<List<int>> payment=new List<List<int>>();
        }
        readonly List<Method> methods=new List<Method>();
        int moveGroup,paymentIndex,selectedSide,selectedIndex,selectedId=-2,picked=-1;
        Zone selectedZone=Zone.None;
        bool hasChoice=>selectedZone!=Zone.None||picked>=0;
        int inspectId,pileSide,pilePage,logPage,helpPage;
        bool showAllPrints;
        Overlay inspectParent;
        Zone pileZone;
        string reasonHint;
        bool isHint;
        static Zone Source(Move m)
        {
            switch(m.verb){
                case "attack":case "flip":case "turn":case "detach":return Zone.Unit;
                case "open":case "trigger":return Zone.Back;
                case "fuse":case "merge":return Zone.Extra;
                case "pendulum":return m.reserve?Zone.High:Zone.Hand;
                case "end":case "pass":case "encore":case "battle":case "stoppendulum":return Zone.None;
                default:return Zone.Hand;
            }
        }
        // Select a stance once. The spell copy (hand or set) is part of
        // the payment, and is selectable by its real location on the cost sheet.
        static (string,bool,int,bool) ActionKind(Move a)=>(a.verb,a.guard,a.from,a.via<0&&a.reserve);
        bool Matches(Move m,Zone z,int index)
        {
            return m.from==index&&Source(m)==z || m.via>=0&&m.via==index&&z==(m.reserve?Zone.Back:Zone.Hand);
        }
        int At(Zone z,int side,int i)
        {
            var p=Board.sides[side];
            switch(z){
                case Zone.Unit:return p.units[i].id;
                case Zone.Hand:return p.hand[i];
                case Zone.Back:return p.supports[i].id;
                case Zone.Ground:return p.ground;
                case Zone.Extra:return p.extra[i];
                case Zone.High:return p.high[i];
                case Zone.Grave:return p.grave[i];
                case Zone.Out:return p.@out[i];
                default:return -2;
            }
        }
        int Verb(string verb)
        {
            for(int n=0;n<Board.actions.Length;n++)if(Board.actions[n].verb==verb)return n;
            return -1;
        }
        bool Usable(Zone z,int index)
        {
            if(!human)return false;
            foreach(var m in Board.actions)
                if(z==Zone.Extra&& (Source(m)==Zone.Extra||Source(m)==Zone.High) || Matches(m,z,index))return true;
            return false;
        }
        void GUIReset()
        {
            pendingDrop=null;stage?.ClearPreview();
            EndDragPayment();
            layoutBoard=null;
            choosingTarget=paymentCommand=false;targetPage=0;
            selectedZone=Zone.None;selectedId=-2;selectedSide=0;selectedIndex=-1;
            methods.Clear();moveGroup=paymentIndex=0;picked=-1;isHint=false;reasonHint=null;
            inspectParent=Overlay.None;logPage=0;
        }
        // Match the full, confirmed history. Immediately return to the ordinary public
        // strategy assistant after a different starter, play, reply or opponent choice.
        Moment Lesson()
        {
            if(!human||match==null)return null;
            if(!Training&&(episode<0||tutorials?.clips==null||episode>=tutorials.clips.Length))return null;
            var actual=match.tape;
            if(actual?.moves==null)return null;
            var lesson=Training?FindDrill(practice.clips[db.Preset(match.practice)],actual.seed):tutorials.clips[episode];
            var expected=lesson?.tape;
            if(expected?.moves==null||(!Training&&match.level!=lesson.level)||
                Board.rev>=expected.moves.Length||actual.moves.Length!=Board.rev||
                actual.version!=expected.version||expected.first!=actual.first||expected.seed!=actual.seed)return null;
            for(int j=0;j<2;j++){
                var a=actual.decks[j];var b=expected.decks[j];
                if(a.id!=b.id||a.main.Length!=b.main.Length||a.extra.Length!=b.extra.Length)return null;
                for(int k=0;k<a.main.Length;k++)if(a.main[k]!=b.main[k])return null;
                for(int k=0;k<a.extra.Length;k++)if(a.extra[k]!=b.extra[k])return null;
            }
            for(int i=0;i<Board.rev;i++)if(!expected.moves[i].Equals(actual.moves[i]))return null;
            return lesson;
        }
        void Hint(bool tutorial=false)
        {
            if(!human||packet.hint<0)return;
            var lesson=Lesson();
            int n=lesson==null?packet.hint:Array.IndexOf(Board.actions,lesson.tape.moves[Board.rev]);
            if(n<0)n=packet.hint;
            if(tutorial && lesson==null){
                int id=db.Id("MM-01");
                for(int k=0;k<Board.actions.Length;k++){
                    var a=Board.actions[k];
                    if(a.verb=="summon"&&packet.source[k]==id&&!a.guard&&a.to==2){n=k;break;}
                }
            }
            var act=Board.actions[n];
            var z=Source(act);
            if(z==Zone.None){GUIReset();picked=n;}
            else Select(z,0,act.from,n);
            isHint=true;
            if(lesson!=null){
                var tip=lesson.hints!=null&&Board.rev<lesson.hints.Length?lesson.hints[Board.rev]:null;
                reasonHint=string.IsNullOrWhiteSpace(tip)?lesson.tip:tip;
            }
            else if(tutorial)reasonHint="Gọi Mèo “Hả?” ở ô sáng để kéo đồng đội từ tay rồi ghép Đồng bộ.";
        }
        void Select(Zone z,int side,int index,int specific=-1)
        {
            // The spell and its monster are two entry points to the same legal move.
            // Preserve an explicit choice when switching between the two.
            if(specific<0&&human&&side==0&&picked>=0&&Matches(Board.actions[picked],z,index))specific=picked;
            GUIReset();
            selectedZone=z;selectedSide=side;selectedIndex=index;
            selectedId=At(z,side,index);
            if(!human||side!=0)return;
            var group=new Dictionary<(string,bool,int,bool),int>();
            int preference=-1;
            for(int k=0;k<Board.actions.Length;k++){
                var a=Board.actions[k];
                if(!Matches(a,z,index))continue;
                var tag=ActionKind(a);
                if(!group.TryGetValue(tag,out int j)){
                    j=methods.Count;methods.Add(new Method());group[tag]=j;
                }
                methods[j].choices.Add(k);
                if(k==specific||specific<0&&k==packet.hint){moveGroup=j;preference=k;}
            }
            if(methods.Count>0){
                // A suggested action may rank a method, but it must not force a
                // position unless the player explicitly asked for a hint.
                SetMethod(moveGroup,preference);
                if(specific<0&&preference>=0&&RoutinePosition(preference)){
                    picked=-1;
                    SetPayment(paymentIndex);
                }
            }
        }
        // An action from the rail or a hand spell identifies the command
        // and payment, not a chosen location for the summoned monster.
        bool SelectCommand(Zone zone,int index,int action)
        {
            Select(zone,0,index,action);
            if(picked!=action)return false;
            if(RoutinePosition(action)){
                picked=-1;
                SetPayment(paymentIndex);
            }
            return true;
        }
        void SetMethod(int index,int preference=-1)
        {
            layoutBoard=null;moveGroup=index;choosingTarget=false;targetPage=0;
            if(preference<0){isHint=false;reasonHint=null;}
            var m=methods[moveGroup];
            if(m.payment.Count==0){
                var map=new Dictionary<(ulong,int,int,int,bool),List<int>>();
                foreach(var k in m.choices){
                    var a=Board.actions[k];var cost=(a.material,a.a,a.b,a.via,a.reserve);
                    if(!map.TryGetValue(cost,out var list)){list=new List<int>();map[cost]=list;m.payment.Add(list);}
                    list.Add(k);
                }
            }
            int which=preference<0?0:m.payment.FindIndex(c=>c.Contains(preference));
            // Flipping a stance or choosing another copy of the same spell must not
            // silently replace the sacrifices the player has just selected.
            if(preference<0&&picked>=0){
                var old=Board.actions[picked];
                var next=Board.actions[m.choices[0]];
                if(old.verb==next.verb&&old.from==next.from&&packet.source[picked]==packet.source[m.choices[0]]){
                    which=m.payment.FindIndex(list=>{
                        var a=Board.actions[list[0]];
                        return a.material==old.material&&a.a==old.a&&a.b==old.b&&a.via==old.via&&a.reserve==old.reserve;
                    });
                }
            }
            SetPayment(Math.Max(0,which),preference);
        }
        List<int> Targets()=>methods[moveGroup].payment[paymentIndex];
        void ChangeTarget(int action)
        {
            if(picked!=action){isHint=false;reasonHint=null;}
            picked=action;
        }
        int PaymentTarget(int i,int preference=-1)
        {
            var list=methods[moveGroup].payment[i];
            if(preference>=0&&list.Contains(preference))return preference;
            if(picked>=0){
                var old=Board.actions[picked];
                foreach(int k in list){
                    var candidate=Board.actions[k];
                    if(candidate.side==old.side&&candidate.to==old.to&&Aim(k)==Aim(picked))return k;
                }
            }
            if(RoutinePosition(list[0])){
                foreach(int slot in centerFirst)
                    foreach(int k in list)if(Board.actions[k].to==slot)return k;
            }
            foreach(int k in list)if(k==packet.hint)return k;
            foreach(int k in list)if(Board.actions[k].to==2)return k;
            return list[0];
        }
        void SetPayment(int i,int preference=-1)
        {
            paymentIndex=i;
            ChangeTarget(PaymentTarget(i,preference));
        }
        Target Aim(int i)
        {
            var a=Board.actions[i];
            switch(a.verb){
                case "summon":case "special":case "merge":case "fuse":case "ritual":case "pendulum":return Target.Empty;
                case "scale":case "set":return Target.Support;
                case "attack":return a.to<0?Target.Direct:Target.Unit;
                case "detach":return Target.Overlay;
                case "cast":case "open":
                    if(a.to<0)return Target.None;
                    switch(db.cards[packet.source[i]].aim){
                        case "Trap":return a.to==5?Target.Ground:Target.Support;
                        case "Discard":return Target.Hand;
                        case "Small":case "Fallen":case "Support":return Target.Grave;
                        default:return Target.Unit;
                    }
                default:return Target.None;
            }
        }
        int AimAt(Zone z,int side,int index)
        {
            if(picked<0||methods.Count==0)return -1;
            foreach(int k in Targets()){
                var a=Board.actions[k];
                if(z==Zone.Ground&&a.side==side&&Aim(k)==Target.Ground)return k;
                if(z==Zone.Grave&&index<0&&a.side==side&&Aim(k)==Target.Grave)return k;
                if(a.to!=index||a.side!=side&&(z!=Zone.Unit||index<5))continue;
                var goal=Aim(k);
                if(z==Zone.Unit&&(goal==Target.Unit||goal==Target.Empty) ||
                    z==Zone.Back&&goal==Target.Support || z==Zone.Hand&&goal==Target.Hand ||
                    z==Zone.Grave&&goal==Target.Grave)return k;
            }
            return -1;
        }
        string VerbLabel(int n)
        {
            var a=Board.actions[n];
            switch(a.verb){
                case "summon":return a.guard?"Úp quái ở thế thủ":"Triệu hồi thường";
                case "special":return a.guard?"Gọi đặc biệt • Thủ":"Gọi đặc biệt • Công";
                case "set":return "Úp lá hỗ trợ";
                case "fuse":case "merge":case "ritual":case "pendulum":
                    string label=a.verb=="pendulum"?"Con lắc":a.verb=="ritual"?"Nghi lễ":
                        a.verb=="merge"?"Dùng phép Dung hợp":db.cards[packet.source[n]].style switch{
                            "link"=>"Link","synchro"=>"Đồng bộ","xyz"=>"Xyz", _=>"Dung hợp" };
                    return label+(a.guard?" • Thủ":" • Công");
                case "scale":return "Đặt thang";
                case "detach":return "Tháo nguyên liệu";
                case "attack":return a.to<0?"Đánh trực tiếp":"Tấn công";
                case "turn":return a.guard?"Chuyển sang thủ":"Chuyển sang công";
                case "flip":return "Triệu hồi lật";
                case "cast":return "Kích hoạt phép";
                case "open":return "Mở phép đã đặt";
                case "trigger":return "Đáp trả từ sân";
                case "hand":return "Đáp trả từ tay";
                case "discard":return "Bỏ xuống mộ";
                case "pass":return "Không đáp trả";
                case "stoppendulum":return "Dừng gọi con lắc";
                case "battle":return "Vào giao tranh";
                case "encore":return "Sang Chính 2";
                case "end":return "Kết thúc lượt";
                default:return a.verb;
            }
        }
        string TargetText(int i)
        {
            var a=Board.actions[i];int j=a.to;
            var side=Board.sides[a.side];
            switch(Aim(i)){
                case Target.Empty:return UnitLabel(j);
                case Target.Support:return "Ô hỗ trợ "+(j+1)+(side.supports[j].id!=-2?" • "+db.Name(side.supports[j].id):"");
                case Target.Ground:return "Phép sân của địch";
                case Target.Unit:
                    var unit=side.units[j];
                    return (j>=5?UnitLabel(j):(a.side==0?"Bạn":"Địch")+" "+(j+1))+" • "+db.Name(unit.id);
                case Target.Hand:return "Bỏ tay "+(j+1)+" • "+db.Name(side.hand[j]);
                case Target.Grave:return "Mộ "+(j+1)+" • "+db.Name(side.grave[j]);
                case Target.Direct:return "Linh thú đối thủ  ·  "+DuelStage.Names[companions[1]];
                case Target.Overlay:return db.Name(side.units[a.from].overlay[j]);
                default:return packet.source[i]>=0?db.Name(packet.source[i]):"";
            }
        }
        static string UnitLabel(int j)=>j>=5?"Ô chung "+(j==5?"trái":"phải"):"Ô quái "+(j+1);
        static string CostSite(int n)=>n<7?UnitLabel(n):"Tay "+(n-6);
        static string ViaSite(Move a)=>a.reserve?"Phép úp "+(a.via+1):"Phép tay "+(a.via+1);
        static bool Paying(Move m,Zone zone,int i)
        {
            if(i<0)return false;
            if(m.via==i&&zone==(m.reserve?Zone.Back:Zone.Hand))return true;
            int n=zone==Zone.Unit?i:zone==Zone.Hand?i+7:-1;
            return n>=0&&n<64&&(m.material&(1UL<<n))!=0;
        }
        string Cost(int n)
        {
            var a=Board.actions[n];
            var paid=new List<string>();
            if(packet.source[n]!=selectedId&&selectedId>=0&&packet.source[n]>=0)
                paid.Add("Gọi "+db.cards[packet.source[n]].original.code);
            if(a.via>=0)paid.Add(ViaSite(a));
            if(a.a>=0 && a.verb=="special")paid.Add("Loại ở mộ "+(a.a+1)+" • "+db.cards[Board.sides[0].grave[a.a]].original.code);
            var field=new List<string>();
            var hand=new List<string>();
            for(int i=0;i<64;i++)if((a.material&(1UL<<i))!=0){
                if(i<7)field.Add(i<5?(i+1).ToString():i==5?"trái":"phải");
                else hand.Add((i-6).ToString());
            }
            if(field.Count>0)paid.Add("Ô "+string.Join(", ",field));
            if(hand.Count>0)paid.Add("Tay "+string.Join(", ",hand));
            var text=string.Join("  +  ",paid);
            return text.Length<75?text:paid[0]+"   /   "+(field.Count+hand.Count)+" nguyên liệu";
        }
        void Inspect(int id)
        {
            if(id<0){Tell("Lá đang úp. Nội dung chưa được công khai.");return;}
            seeSource=false;inspectId=id;inspectParent=overlay;overlay=Overlay.Inspect;
        }
        void OpenPile(int side,Zone zone)
        {
            if(zone==Zone.Deck&&side==0&&!isReview&&StartingList!=null){ViewStartingList();return;}
            if(zone==Zone.Deck){Tell("Bộ chính còn "+Board.sides[side].deck+" lá. Thứ tự rút được giữ kín.");return;}
            if(zone==Zone.Extra && side==1 && Board.sides[side].high.Length==0){Tell("Bộ phụ của đối thủ đang úp.");return;}
            showAllPrints=false;pilePage=0;pileZone=zone;pileSide=side;Pop(Overlay.Pile);
        }
        void SelectOrUse(Zone z,int side,int index)
        {
            if(canPlay&&choosingTarget){
                int action=AimAt(z,side,index);
                if(action>=0){Do(action);return;}
                if(z!=selectedZone||side!=selectedSide||index!=selectedIndex){Tell(TargetInstruction());return;}
            }
            int id=At(z,side,index);
            if(id==-2){GUIReset();return;}
            if(id<0){Tell("Đối thủ đang úp lá này.");return;}
            if(isReview||!human||side!=0){Inspect(id);return;}
            if(selectedZone==z&&selectedSide==side&&selectedIndex==index)GUIReset();
            else Select(z,side,index);
        }
    }
}
