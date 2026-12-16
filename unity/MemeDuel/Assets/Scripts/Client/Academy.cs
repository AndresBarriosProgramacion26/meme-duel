using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.Swatch;

namespace MemeDuel
{
#pragma warning disable CS0649
    [Serializable] internal sealed class StudyBook { public StudyLesson[] lessons; }
    [Serializable] internal sealed class StudyLesson
    {
        public int level,start,answer;
        public string key,title,intro,question,summary;
        public string[] choices,feedback;
        public StudyTask[] turns;
        public string Token=>key+"-"+start;
    }
    [Serializable] internal sealed class StudyTask { public string verb,code,goal,hint,result; }
#pragma warning restore CS0649

    // Each checkpoint uses Rust's pure review operation. Practising a move
    // never replaces the active engine slot, a match save or an online room.
    internal sealed partial class DuelClient
    {
        enum StudyPart { Card, Method, Spell, Material, Destination, Result }
        StudyBook book;
        StudyPart studyPart;
        int studyPick,studyStep,studyAction,studySource,quizChoice=-1;
        ulong studyPaid;
        bool studyExtra,studySummary,studyPlaced,studyQuiz,studySolo;
        bool StudyCanTry=>studyPart==StudyPart.Card&&!StudyOpensExtra&&!studyExtra&&
            (studyStep>0||studyPick>0)&&studyMistake==null;
        bool StudyFinding=>studySolo&&StudyCanTry;
        string studyMistake;
        Moment studyLine;
        StudyLesson CurrentStudy=>book.lessons[studyPick];
        StudyTask Exercise=>CurrentStudy.turns[studyStep];
        Move Intended=>studyLine.tape.moves[CurrentStudy.start+studyStep];
        Color StudyColor=>CurrentStudy.level==0?Mint:CurrentStudy.level==1?Sky:Sun;
        static readonly string[] Levels={"Cơ bản","Phối hợp","Nâng cao"};

        bool StudyDone(StudyLesson item)=>Array.IndexOf(profile.lessonsDone,item.Token)>=0;
        int ResumeStep=>profile.lastLesson==CurrentStudy.Token&&profile.nextExercise>0
            &&profile.nextExercise<=CurrentStudy.turns.Length?profile.nextExercise-1:-1;
        int FirstStudy()
        {
            int cursor=Array.FindIndex(book.lessons,t=>t.Token==profile.lastLesson);
            if(cursor>=0&&(profile.nextExercise>0||!StudyDone(book.lessons[cursor])))return cursor;
            int next=Array.FindIndex(book.lessons,t=>!StudyDone(t));
            return next<0?Math.Max(0,cursor):next;
        }
        void LoadStudyBook()
        {
            if(book==null)book=JsonUtility.FromJson<StudyBook>(Resources.Load<TextAsset>("GameArt/academy").text);
            profile.lessonsDone??=Array.Empty<string>();
            ChooseLesson(FirstStudy());
        }
        void OpenAcademy()
        {
            LoadStudyBook();
            // Learning starts with the next playable move. The quiz is optional.
            if(StudyDone(CurrentStudy)&&ResumeStep<0)Change(Place.Academy);
            else StartStudy(Math.Max(0,ResumeStep));
        }
        void OpenStudyList()
        {
            LoadStudyBook();
            Change(Place.Academy);
        }
        void ChooseLesson(int index)
        {
            studyPick=index;quizChoice=-1;studySummary=studyQuiz=false;
            studyLine=Array.Find(reel.clips,c=>c.key==CurrentStudy.key)
                ??Array.Find(tutorials.clips,c=>c.key==CurrentStudy.key)
                ??Array.Find(practice.clips,c=>c.key==CurrentStudy.key);
        }
        void StudyBack()
        {
            if(page==Place.Guided)LeaveStudy(false);
            else if(studySummary||studyQuiz)ChooseLesson(studyPick);
            else Home();
        }
        void LeaveStudy(bool finished)
        {
            stage.CancelScene();waitingForSeal=false;
            match=null;packet=null;studySummary=finished;
            studyExtra=studyQuiz=false;quizChoice=-1;
            Change(Place.Academy);
        }
        void StudyKeys()
        {
            bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
            if(page==Place.Academy){
                if(studySummary){
                    if(enter)NextStudy();
                    return;
                }
                if(Input.GetKeyDown(KeyCode.UpArrow)&&studyPick>0)ChooseLesson(studyPick-1);
                if(Input.GetKeyDown(KeyCode.DownArrow)&&studyPick+1<book.lessons.Length)ChooseLesson(studyPick+1);
                if(studyQuiz)for(int i=0;i<3;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))quizChoice=i;
                if(enter)StartStudy(Math.Max(0,ResumeStep));
                return;
            }
            if(stage.Busy||waitingForSeal){
                if(Input.GetKeyDown(KeyCode.Space))SkipStudyAnimation();
                return;
            }
            if(Input.GetKeyDown(KeyCode.LeftArrow)&&studyStep>0){StartStudy(studyStep-1,true);return;}
            if(Input.GetKeyDown(KeyCode.Backspace)){RetryStudy();return;}
            if(studyPart==StudyPart.Result){
                if(enter||Input.GetKeyDown(KeyCode.Space))AdvanceStudy();
                return;
            }
            if(enter&&studyPart==StudyPart.Method){PickStudyMethod();return;}
            if(Input.GetKeyDown(KeyCode.H)&&StudyCanTry){studySolo=!studySolo;return;}
            var ids=studyExtra?Board.sides[0].extra:Board.sides[0].hand;
            for(int i=0;i<Math.Min(9,ids.Length);i++){
                if(!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))continue;
                StudyTap(studyExtra?Zone.Extra:Zone.Hand,0,i);
                return;
            }
        }
        void StartStudy(int step,bool revisit=false)
        {
            stage.CancelScene();waitingForSeal=false;
            studySummary=studyQuiz=false;
            episode=-1;isReview=false;showResult=false;
            match=new MatchFile{home="Bạn",away="Máy tập",mine=profile.familiar,rival=RivalPet(profile.familiar)};
            Change(Place.Guided);Apply();stage.ResetCompanions();
            studyStep=step;
            packet=Engine.Review(studyLine.tape,CurrentStudy.start+studyStep);
            stage.State(Board);
            PrepareStudy();
            if(page==Place.Guided&&!revisit)RememberStudy(studyPick,step+1);
        }
        void RememberStudy(int pick,int next)
        {
            profile.lastLesson=book.lessons[pick].Token;
            profile.nextExercise=next;
            SaveProfile();
        }
        void PrepareStudy()
        {
            var m=Intended;
            studyAction=Array.IndexOf(Board.actions,m);
            if(studyAction<0||Board.actor!=0||Exercise.verb!=m.verb||
                (!string.IsNullOrEmpty(Exercise.code)&&packet.source[studyAction]!=db.Id(Exercise.code))){
                LeaveStudy(false);
                Tell("Tình huống đã đổi trong bản luật này. Hãy chọn bài khác.",5);
                return;
            }
            // The next Rust packet no longer contains the move we just made.
            studySource=packet.source[studyAction];
            ResetStudyChoice();
        }
        void RetryStudy()
        {
            if(studyPart==StudyPart.Result)StartStudy(studyStep,true);
            else ResetStudyChoice();
        }
        void ResetStudyChoice()
        {
            studyPart=Source(Intended)==Zone.None?StudyPart.Method:StudyPart.Card;
            studyExtra=studySolo=false;studyMistake=null;studyPaid=0;studyPlaced=false;
        }
        void PickStudyMethod()
        {
            studyMistake=null;studyExtra=false;
            if(Intended.via>=0)studyPart=StudyPart.Spell;
            else StudyMaterials();
        }
        // The replay already fixes an ordinary summon slot. Only ask for a
        // meaningful destination (a card, opponent, scale or shared Link zone).
        bool StudyNeedsTarget=>Aim(studyAction) switch{
            Target.None=>false,
            Target.Empty=>Intended.to>=5,
            _=>true
        };
        void StudyMaterials()
        {
            if(studyPaid!=Intended.material)studyPart=StudyPart.Material;
            else if(!studyPlaced&&StudyNeedsTarget)studyPart=StudyPart.Destination;
            else ResolveStudy();
        }
        void ResolveStudy()
        {
            var before=Board;
            packet=Engine.Review(studyLine.tape,before.rev+1);
            stage.Play(before,Board,Intended,!profile.shortEffects&&!profile.reduced);
            studyMistake=null;studyPart=StudyPart.Result;studyExtra=false;
            if(studyStep+1<CurrentStudy.turns.Length){
                // Repeating a previous step must not move the resume point back.
                if(ResumeStep>=0&&ResumeStep<studyStep+1)RememberStudy(studyPick,studyStep+2);
            }else{
                if(!StudyDone(CurrentStudy)){
                    var passed=new List<string>(profile.lessonsDone){CurrentStudy.Token};
                    profile.lessonsDone=passed.ToArray();
                }
                int next=FollowingStudy();
                RememberStudy(next<0?studyPick:next,0);
            }
        }
        int FollowingStudy()
        {
            for(int i=1;i<book.lessons.Length;i++){
                int k=(studyPick+i)%book.lessons.Length;
                if(!StudyDone(book.lessons[k]))return k;
            }
            return -1;
        }
        Deck StudyDeck=>studyLine?.tape?.decks?.Length>0?studyLine.tape.decks[0]:null;
        int StudyPracticeIndex()
        {
            var key=StudyDeck?.id;
            if(string.IsNullOrEmpty(key)||practice?.clips==null)return -1;
            int index=Array.FindIndex(practice.clips,c=>c?.key==key);
            // Practice saves are keyed by the stock deck at the same index.
            // Never fall back to deck zero or the last free match selection.
            return index>=0&&index<db.decks.Length&&db.decks[index].id==key?index:-1;
        }
        void ShowStudyPractice()
        {
            int index=StudyPracticeIndex();
            if(index>=0){ShowTraining(index);return;}
            GoSetup();
            Tell("Không tìm thấy bộ bài này. Hãy chọn lại bộ mẫu.",5);
        }
        void NextStudy()
        {
            int next=FollowingStudy();
            if(next<0){ShowStudyPractice();return;}
            ChooseLesson(next);
            StartStudy(Math.Max(0,ResumeStep));
        }
        void SkipStudyAnimation()
        {
            waitingForSeal=false;stage.CancelScene();stage.State(Board);
        }
        void AdvanceStudy()
        {
            if(studyStep+1==CurrentStudy.turns.Length){LeaveStudy(true);return;}
            studyStep++;PrepareStudy();
        }
    }
}
