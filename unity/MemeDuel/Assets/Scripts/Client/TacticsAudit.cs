using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        // Recreate a response window from legal moves. Even the two stress cases
        // with custom decks are ordinary tapes that Rust validates on resume.
        IEnumerator Scenario(string home,string away,uint seed,int first,int turn,int level=1)
        {
            var initial=Engine.Start(db,db.Preset(home),db.Preset(away),seed,first,null);
            for(int i=0;i<turn;i++){
                Verify(initial.state.rev==i&&!initial.state.Over,"scenario prefix "+i);
                initial=initial.state.actor==0?Engine.Play(i,initial.hint):Engine.Bot(i,level);
            }
            yield return InPosition(JsonUtility.FromJson<Tape>(Engine.Save()),level);
        }
        IEnumerator Fixture(string name)
        {
            var file=Path.Combine(Option("-duelCases"),name+".json");
            yield return InPosition(JsonUtility.FromJson<Tape>(File.ReadAllText(file)),1);
        }
        IEnumerator InPosition(Tape tape,int level)
        {
            var initial=Engine.Resume(tape);
            episode=-1;
            match=new MatchFile { episode=-1,first=tape.first,mine=0,rival=1,level=level,
                home=tape.decks[0].name,away=tape.decks[1].name,tape=tape };
            OpenMatch(initial,false);
            toastEnd=wait=0;
            Verify(canPlay&&Board.rev==tape.moves.Length,"resume at a decision");
            yield return Drawn;yield return Drawn;
        }
        Vector2 CardPoint(int index)
        {
            int count=Board.sides[0].hand.Length;
            return new Vector2(HandLayout.Center(0,count,index,isReview).x,828);
        }
        IEnumerator ClickHand(int position)
        {
            int index=position-1;
            yield return HitPoint(CardPoint(index),"hand "+position);
            Verify(selectedZone==Zone.Hand&&selectedIndex==index,"specific hand position "+position);
        }
        // Model the same selection transition as Left/Right on a focused card.
        // Committing a method, entering a target or paying still requires a GUI click.
        IEnumerator NextMethod(int delta=1){
            SetMethod((moveGroup+delta+methods.Count)%methods.Count);
            yield return Drawn;
        }
        IEnumerator NextPayment(){
            SetPayment((paymentIndex+1)%methods[moveGroup].payment.Count);
            yield return Drawn;
        }
        IEnumerator PeekLink(int number)
        {
            yield return Press("Mắt xích "+number);
            Verify(overlay==Overlay.Inspect&&inspectId==Board.chain[number-1].id,"correct response");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.Chain&&chainPage==(number-1)/5,"return to chain");
        }
        IEnumerator DirectTargetTest()
        {
            var demo=Array.Find(reel.clips,c=>c.key=="direct");
            var tape=JsonUtility.FromJson<Tape>(JsonUtility.ToJson(demo.tape));
            int n=demo.step;
            var hit=tape.moves[n];
            Verify(hit.verb=="attack"&&hit.to<0,"direct test action");
            Array.Resize(ref tape.moves,n);
            yield return InPosition(tape,1);
            var attacker=stage.Find(Zone.Unit,0,hit.from);
            yield return HitPoint(stage.Bounds(attacker).center,"select attacker");
            if(!DirectChoice(out _))yield return NextMethod();
            Verify(DirectChoice(out int index)&&Board.actions[index].Equals(hit),"only advertised action can target a companion");
            for(int seat=0;seat<2;seat++){
                var meter=LifeFrame(seat);
                var point=stage.DefendedUI(seat);
                Verify(Math.Abs(point.x-meter.center.x)<26&&point.y>meter.yMax+68&&point.y<meter.yMax+148,"life gauge above companion "+seat);
            }
            Snap("aim-companion");
            G.Probe=LifeFrame(1).center;G.ProbeClick=true;
            yield return Drawn;
            Verify(!G.Consumed&&Board.rev==n&&picked==index,"noninteractive LP");
            G.ProbeClick=false;G.Probe=noPointer;
            yield return HitPoint(stage.DefendedUI(1),"direct companion");
            Verify(Board.rev==n+1&&stage.Striking&&stage.Direct&&stage.DefendingSeat==1,"chosen direct attack");
            for(int i=0;i<180&&stage.Striking;i++){
                Verify(Vector2.Distance(stage.DefendedUI(1),stage.StrikeDestination)<.06f,"response and impact stay aligned");
                if(stage.StrikeAge>=.14f){Snap("companion-recoil");break;}
                yield return Drawn;
            }
            Verify(stage.DirectContact,"target connected");
            stage.CancelScene();
            Verify(stage.AtRest&&stage.DefendingSeat<0,"cancel releases brace");
            stage.podiums[1].gameObject.SetActive(false);
            try{
                var fallback=stage.DefendedUI(1);
                Verify(Mathf.Abs(fallback.x-800)<1&&fallback.y<120,"seat without companion");
            }finally{stage.podiums[1].gameObject.SetActive(true);}
        }
        IEnumerator TacticsTest()
        {
            profile.reduced=false;profile.coach=true;
            yield return Scenario("meo","ai-hoi",105,0,0);
            Hint(true);yield return Drawn;
            Verify(isHint&&reasonHint!=null&&selectedId==db.Id("MM-01"),"coaching");
            yield return NextMethod();
            Verify(!isHint&&reasonHint==null&&Board.actions[picked].guard,"stale advice removed");

            yield return Scenario("cs","one-piece",11170,1,4);
            yield return ClickHand(5);
            int ground=AimAt(Zone.Ground,1,0);
            Verify(ground>=0&&Aim(ground)==Target.Ground&&Board.actions[ground].to==5,"target field spell");
            Verify(selectedId==db.Id("CS17")&&TargetText(ground).Contains("Phép sân"),"target label");
            var cast=Board.actions[ground];
            yield return Press(CommandKey(picked));
            Verify(choosingTarget&&Board.rev==4,"choose a field target first");
            Snap("ground");
            yield return HitPoint(stage.Bounds(stage.Find(Zone.Ground,1,0)).center,"enemy field spell");
            Verify(Board.rev==5&&match.tape.moves[4].Equals(cast),"field click commits field target");

            yield return Scenario("doraemon","dau-do",10252,0,4);
            yield return ClickHand(1);
            int grave=AimAt(Zone.Grave,0,-1);
            Verify(grave>=0&&Board.actions[grave].to==1&&AimAt(Zone.Grave,0,0)==-1,"card deeper in grave");
            string revived=db.Name(Board.sides[0].grave[1]);
            Snap("grave");
            yield return Press(CommandKey(picked));
            Verify(overlay==Overlay.Pile&&choosingTarget,"choose a grave target first");
            Snap("revive");yield return Press(revived);
            Verify(Board.rev==5&&match.tape.moves[4].to==1,"grave click commits the selected index");

            yield return Scenario("pokemon","vtuber",14094,0,0);
            yield return ClickHand(3);
            for(int i=0;i<6&&Board.actions[picked].verb!="set";i++)yield return NextMethod();
            Verify(Board.actions[picked].verb=="set","set first copy of ritual");
            yield return Press(CommandKey(picked));
            Verify(Board.sides[0].supports[2].id==db.Id("PK13"),"auto-set one ritual");
            yield return WaitForHuman(false);
            yield return ClickHand(2);
            Verify(selectedId==db.Id("PK16")&&Cost(picked).Contains("Phép tay 4"),"remaining copy in hand");
            Snap("via-hand");
            Verify(methods.Count==2,"copies of one spell do not duplicate the stance menu");
            int reserveCost=methods[moveGroup].payment.FindIndex(g=>Board.actions[g[0]].reserve);
            Verify(reserveCost>=0,"reserve copy is available");
            yield return Press(CommandKey(picked));
            yield return Press((reserveCost+1)+"  /  ",-1,true);
            Verify(Board.actions[PaymentTarget(selectedPayment)].reserve,"choose the set copy by location");
            yield return Press("Quay lại");
            SetPayment(reserveCost);yield return Drawn;
            Verify(Cost(picked).Contains("Phép úp 3"),"reserve spell origin");
            Snap("via-table");
            yield return Press(CommandKey(picked));
            yield return Press("Đọc Phép úp 3");
            Verify(overlay==Overlay.Inspect&&inspectId==db.Id("PK13"),"reserve spell details");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.Materials,"return from inspection");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.None&&Board.rev==1,"preview does not act");
            int asUnit=picked;
            yield return HitPoint(stage.Bounds(stage.Find(Zone.Back,0,2)).center,"paired spell");
            Verify(asUnit==picked&&selectedZone==Zone.Back,"transition from ritual to its supporting spell");
            yield return ClickHand(2);
            Verify(asUnit==picked,"back to the same ritual preserves the actual cost");

            yield return Scenario("brainrot","ai-hoi",2466,1,5);
            yield return ClickHand(2);
            var old=Board.actions[picked];
            Verify(selectedId==db.Id("BR-15")&&old.to==5&&old.verb=="merge","fusion into left shared slot");
            yield return NextPayment();
            var alternate=Board.actions[picked];
            Verify(alternate.material!=old.material&&alternate.to==5,"changing cost preserves destination");
            yield return NextMethod();
            var guard=Board.actions[picked];
            Verify(guard.guard&&guard.to==5&&guard.material==alternate.material,"guard preserves material");
            yield return NextPayment();
            var again=Board.actions[picked];
            yield return NextMethod(-1);
            Verify(!Board.actions[picked].guard&&Board.actions[picked].to==again.to&&
                Board.actions[picked].material==again.material,"attack preserves material");
            int previous=picked;
            yield return Press(CommandKey(picked));Snap("material");
            Verify(materialOptions.Count>1&&ingredients.Count>1,"several legal costs");
            int bit=ingredients.Find(x=>(Board.actions[previous].material&(1UL<<x))==0);
            Verify(ingredients.Contains(bit),"alternative available");
            yield return Press(CostSite(bit));
            Verify(requiredCards==(1UL<<bit)&&picked==previous,"filter is a proposal");
            foreach(int i in materialOptions)Verify((Board.actions[PaymentTarget(i)].material&requiredCards)!=0,"only compatible costs");
            Snap("narrowed");
            yield return Press("Lá được gọi");
            Verify(inspectId==db.Id("BR-E4"),"spell shows the summoned monster");
            yield return Press("Quay lại");
            int proposal=PaymentTarget(selectedPayment);
            yield return Press("DÙNG NHÓM NÀY");
            Verify(picked==proposal&&picked!=previous&&Board.rev==5&&overlay==Overlay.None,"preview before play");
            Verify(Board.actions[picked].to==5,"chosen slot kept");
            Snap("proposed");
            yield return Press("Bộ phụ");
            yield return Press(db.Name(db.Id("BR-E4")));
            Verify(picked==proposal&&selectedZone==Zone.Extra,"same payment viewed from the boss");
            yield return ClickHand(2);
            Verify(picked==proposal,"same payment viewed from the spell");
            var chosen=Board.actions[picked];
            yield return Press(CommandKey(picked));
            Verify(overlay==Overlay.Materials,"fusion payment is never implicit");
            yield return Press("DÙNG NHÓM NÀY");
            if(choosingTarget)yield return Press(TargetText(picked));
            Verify(Board.rev==6&&match.tape.moves[5].Equals(chosen),"committed exact fusion");

            yield return Scenario("toang","cs",35,0,14);
            Verify(OpeningAction().Contains("Ô chung trái")&&OpeningAction().Contains("Ô quái 3")&&
                OpeningAction().Contains(db.Name(db.Id("TG-08"))),"attack threat uses public target");
            Snap("threat");yield return Press("Xem chuỗi");Snap("attack");
            yield return PeekLink(1);yield return Press("Về bàn đấu");
            Verify(Board.rev==14&&overlay==Overlay.None,"view only");
            yield return Press("ready/0");
            Verify(picked>=0&&Board.actions[picked].verb!="pass","hold legal response");
            Snap("answer");
            yield return Press("Xem chuỗi");
            yield return Press("Về bàn đấu");
            Verify(picked>=0&&Board.rev==14,"response held");
            yield return Press(CommandKey(picked));
            Verify(Board.rev==15,"commit reply");

            yield return DirectTargetTest();
            yield return Fixture("direct");
            Verify(OpeningAction().Contains("trực tiếp"),"direct attack");
            Snap("direct");
            yield return Scenario("ai-hoi","brainrot",86452324,0,11);
            Verify(OpeningAction().Contains("phép Dung hợp")&&OpeningAction().Contains(db.Name(db.Id("BR-15"))),"fusion spell visible");
            Snap("fusion");
            yield return Press("Không đáp trả",1);
            Verify(stage.Materials.Count==3&&stage.Materials[0]==db.Id("CE1-BR4")&&stage.Materials[1]==db.Id("RL6")&&
                stage.Materials[2]==db.Id("BR-02"),"AI material includes the card publicly paid from hand");
            Verify(stage.SummonedCode=="BR-E3","merge shows the result, not the enabling spell");
            yield return Scenario("sekai","toang",80491625,0,8,2);
            Verify(OpeningAction().Contains("phép Nghi lễ")&&OpeningAction().Contains(db.Name(db.Id("TG-13"))),"ritual spell visible");
            Snap("ritual");
            yield return Press("Không đáp trả",1);
            Verify(stage.Materials.Count==2&&stage.Materials[0]==db.Id("TG-08")&&stage.Materials[1]==db.Id("TG-12"),
                "true ritual hand costs after resuming a chain");
            Verify(stage.SummonedCode=="TG-11","ritual result");
            for(int i=0;i<180&&stage.Elapsed<.55f;i++)yield return Drawn;
            Snap("enemy-ritual");
            yield return Fixture("chain");
            Verify(Board.chain.Length==9,"long chain active");
            yield return Press("Xem chuỗi");
            Verify(chainPage==1,"last response first");
            Snap("chain9");yield return PeekLink(9);
            yield return Press("Trước",0);yield return PeekLink(1);Snap("chain1");
            yield return Press("Về bàn đấu");
            Verify(Board.rev==20&&overlay==Overlay.None,"chain dismissed");

            yield return Fixture("payments");
            yield return ClickHand(6);
            for(int i=0;i<12;i++){
                if(methods[moveGroup].payment.Count==120)break;
                yield return NextMethod();
            }
            Verify(methods[moveGroup].payment.Count==120&&Board.actions.Length==1296,"all 120 costs");
            yield return Press(CommandKey(picked));
            Verify(ingredients.Count==10&&optionPage==0,"ten filters");
            Snap("cost120");
            yield return HitPoint(new Vector2(1445,500),"filter page 2");
            Verify(ingredientPage==1,"second filter page");
            int required=ingredients[9];
            yield return Press(CostSite(required));
            int next=ingredients.Find(x=>x!=required&&ingredients.IndexOf(x)>=7);
            Verify(ingredientPage==1&&ingredients.IndexOf(next)>=7,"filter remains on current page");
            yield return Press(CostSite(next));
            Verify(requiredCards==((1UL<<required)|(1UL<<next))&&materialOptions.Count==8,"intersection of two costs");
            Snap("cost8");
            yield return Press("Bỏ chọn");
            Verify(requiredCards==0&&materialOptions.Count==120,"clear all filters");
            int basePage=selectedPayment/GroupsPerPage;
            Verify(optionPage==basePage,"clear filter keeps current proposal in view");
            yield return HitPoint(new Vector2(1445,602),"next option page");
            Verify(optionPage==basePage+1,"next option page");
            int row=optionPage*GroupsPerPage;
            yield return Press((row+1)+"  /  ",-1,true);
            Verify(selectedPayment==row,"pick group on the next page");
            yield return Press("DÙNG NHÓM NÀY");
            Verify(paymentIndex==row&&Board.rev==5,"valid selected payment");
            // With the current Tuner the eleventh card is drawn on move 63.
            yield return Scenario("phong-an","khoi",12,0,63);
            Verify(Board.sides[0].hand.Length==11,"wide hand");
            for(int i=1;i<=11;i++)yield return ClickHand(i);
            Snap("wide");
            yield return Press("Kết thúc lượt",1);
            if(overlay==Overlay.EndTurn)yield return Press("Kết thúc lượt");
            yield return WaitForHuman(false);
            Verify(Board.phase=="discard"&&Board.sides[0].hand.Length==11,"force hand limit");
            int discardAt=Board.rev;
            yield return ClickHand(11);Snap("discard");
            yield return Press("Bỏ xuống mộ");
            Verify(Board.sides[0].hand.Length==10&&match.tape.moves[discardAt].from==10,"discard rightmost card");
            yield return Scenario("doraemon","ai-hoi",137,0,18);
            var begin=Engine.Review(match.tape,17);
            stage.Play(begin.state,Board,null,true);
            yield return ClickHand(1);
            Verify(stage.Busy,"selection while a new turn animates");
            string graveName=db.Name(Board.sides[0].grave[2]);
            yield return HitPoint(stage.Bounds(stage.Find(Zone.Grave,0,0)).center,"open grave during draw");
            Verify(stage.Busy&&overlay==Overlay.Pile,"frozen draw");
            yield return Press("Quay lại");
            Verify(Board.rev==18,"viewing the pile during transition never commits a move");
            stage.CancelScene();yield return Drawn;
            yield return Press(CommandKey(picked));
            yield return Press(graveName);
            Verify(Board.rev==19&&match.tape.moves[18].to==2,"confirmed during draw");
            yield return Scenario("mixi","naruto",171,0,1);
            Verify(Verb("special")>=0,"special opportunity");
            yield return Press("Kết thúc lượt",1);
            Verify(overlay==Overlay.EndTurn,"warn before leaving a possible special");
            yield return Press("Quay lại");
            Verify(overlay==Overlay.None&&Board.rev==1,"cancelled end");
            Debug.Log("Tactics PASS • "+clicks+" clicks • targeted casts, stance, materials, chain, wide hand");
        }
    }
}
