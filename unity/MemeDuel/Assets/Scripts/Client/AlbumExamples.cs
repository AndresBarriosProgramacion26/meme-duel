using System;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    // The library stores legal moves and stable preset identifiers only. Like any
    // replay, the visual state is always reconstructed by Rust with both hands private.
    internal sealed class AlbumExamples
    {
#pragma warning disable CS0649
        [Serializable] sealed class Bundle { public int version; public Line[] lines; }
        [Serializable] sealed class Line
        {
            public string code,home,away;
            public int first,step,seed;
            public Move[] moves;
        }
#pragma warning restore CS0649
        readonly Library db;
        readonly Dictionary<int,Line> rows=new Dictionary<int,Line>();
        public int Count=>rows.Count;
        public bool Has(int id)=>rows.ContainsKey(id);

        public AlbumExamples(Library cards)
        {
            db=cards;
            var asset=Resources.Load<TextAsset>("GameArt/album-lines");
            if(!asset)return;
            var bundle=JsonUtility.FromJson<Bundle>(asset.text);
            Resources.UnloadAsset(asset);
            if(bundle?.version!=db.version||bundle.lines==null)return;
            foreach(var row in bundle.lines){
                if(row==null||row.moves==null||row.step<0||row.step>=row.moves.Length||row.moves.Length>3000||
                    row.first<0||row.first>1||row.seed<0)continue;
                int id=db.Id(row.code);
                if(id<0||db.cards[id].original.held||db.cards[id].original.code!=row.code||rows.ContainsKey(id))continue;
                if(db.decks[db.Preset(row.home)].id!=row.home||db.decks[db.Preset(row.away)].id!=row.away)continue;
                rows.Add(id,row);
            }
        }

        public Tape Example(int id,out int step)
        {
            var row=rows[id];
            step=row.step;
            return new Tape{
                version=db.version,first=row.first,seed=checked((ulong)row.seed),
                decks=new[]{db.decks[db.Preset(row.home)],db.decks[db.Preset(row.away)]},
                moves=row.moves
            };
        }
    }

    internal sealed partial class DuelClient
    {
        AlbumExamples examples;
        int exampleId=-1,exampleStart;
        bool FromAlbum=>isReview&&exampleId>=0;
        string exampleLabel,exampleTarget,exampleOutcome;
        void ShowExample(int id)
        {
            if(page!=Place.Library||examples==null||!examples.Has(id))return;
            try{
                var tape=examples.Example(id,out int step);
                // Check the entire sequence before leaving the album or the deck editor.
                var finish=Engine.Review(tape,tape.moves.Length);
                var initial=Engine.Review(tape,step);
                int n=Array.IndexOf(initial.state.actions,tape.moves[step]);
                if(n<0||initial.state.actor!=0||(initial.source[n]!=id&&initial.via[n]!=id))
                    throw new InvalidOperationException("Nước minh họa chưa khớp với lá đang chọn.");
                exampleId=id;exampleStart=clipStart=step;endStep=tape.moves.Length;
                archivePick=reel.clips.Length;runAt=-1;episode=-1;
                match=new MatchFile{tape=tape,mine=profile.familiar,rival=(profile.familiar+2)%4,
                    home=tape.decks[0].name,away=tape.decks[1].name};
                playingReplay=true;
                OpenMatch(initial,true);
                exampleLabel=ExampleOutcome.Heading(db,id,initial,n,VerbLabel(n));
                exampleTarget=ExampleOutcome.Before(db,id,initial,n,TargetText(n));
                exampleOutcome=ExampleOutcome.After(db,id,initial,finish,n);
                wait=1.42f;
            }catch(Exception e){
                if(isAudit)throw;
                if(FromAlbum)ExitReview();
                Tell("Chưa mở được ví dụ. "+e.Message);
            }
        }
        void RewindExample(int step)
        {
            var initial=Engine.Review(match.tape,step);
            stage.CancelScene();
            packet=initial;stage.ResetCompanions();stage.State(Board);
            clipStart=step;lastShotTurn=-1;
            GUIReset();history.Clear();historyTeam.Clear();Record(Board);
            replayFrozen=false;playingReplay=true;wait=1.1f;
        }
        void ExamplePanel()
        {
            var c=db.cards[exampleId];
            bool done=Board.rev>=endStep&&!stage.Busy;
            Border(R(1298,388,277,245),Panel,Thin,14);
            Picture(R(1312,402,81,81*Prints.FaceH/(float)Prints.FaceW),prints.Get(exampleId),null,5);
            Mid(R(1402,402,159,26),c.original.code+"    /    "+(done?"KẾT QUẢ":"MỤC TIÊU"),14,Mint,Face.Bold,11);
            Text(R(1404,430,155,54),exampleLabel,16,Sun,Face.Bold,TextAnchor.MiddleCenter,true,12);
            if(Button(R(1405,490,153,40),"Đọc lá",null,true,15)){Inspect(exampleId);return;}
            Box(R(1316,544,240,1),Thin);
            Text(R(1319,552,235,67),done?exampleOutcome:exampleTarget,15,Ivory,Face.Bold,TextAnchor.MiddleCenter,true,12);
            if(exampleStart>0){
                if(Button(R(1307,682,259,44),clipStart==0?"Đến nước minh họa":"Xem từ đầu ván",null,true,16)){
                    RewindExample(clipStart==0?exampleStart:0);return;
                }
            }
        }
    }
}
