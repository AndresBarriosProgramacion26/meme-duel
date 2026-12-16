using System;
using static MemeDuel.SealSource;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    // Optional local footage, silent unless the player specifically opts in. The normal six cards are always available
    // while the OS decoder starts, seeks or fails. This object owns no card art.
    internal sealed class SealVideo : IDisposable
    {
        public const float Earliest=2.8f;
        readonly Transform owner;
        readonly Action<SealSource,bool> report;
        GameObject host;
        VideoPlayer player;
        ClipSound track;
        float gain;
        internal AudioSource Output=>track?.Output;
        // SealReveal can fade out or be skipped without requesting another
        // texture. Always close the audio gate independently in Update.
        public void SetGain(float time,float value)
        {
            if(track==null)return;
            double local=time-SceneStart;
            gain=Ready&&local>=0&&local<end?value:0;
            if(!(gain>0)||tick<Time.frameCount-1||seeking)track.Mix(0);
        }
        bool started,disposed,primed,seeking;
        int tick=-1;
        float previous=-1;
        double offset,end,tolerance,seekDeadline;
        int cue;
        ClipTimes frames;
        SealSource source;
        public ClipRotation Rotation=>source?.Rotation??default;
        Texture2D exact;
        // One unmodified frame at native resolution. A 60 fps clip shown at
        // 30 fps can otherwise skip precisely the chosen frame of the punch.
        RenderTexture contact;
        double impactAt,contactAt,requested;
        long contactIndex;
        bool sampling,showContact;
        double halfStep;
        public bool Matched=>showContact&&(contact||exact);

        public SealVideo(Transform owner,Action<SealSource,bool> report){this.owner=owner;this.report=report;}
        public float SceneStart{get;private set;}=Earliest;
        public float Length=>(float)end;
        public double SourceTime=>Matched?contactAt:Ready?player.time:-1;
        public long FrameIndex=>Matched?contactIndex:Ready?player.frame:-1;
        public bool Ready=>!disposed&&primed&&player&&player.isPrepared;

        public async void Prepare(SealSource choice)
        {
            if(started||disposed||!owner)return;
            started=true;
            try{
                string root=Application.streamingAssetsPath;
                var file=await Task.Run(()=>choice==null?FromGame(root):choice.Unchanged()?choice:null);
                // Await resumes on the Unity thread. A skip or scene change may
                // have disposed the celebration while the file was being probed.
                if(disposed||!owner)return;
                if(file==null||!file.Rotation.Valid){report(choice,false);return;}
                source=file;cue=file.Cue();frames=file.Times;
                host=new GameObject("X1");
                host.SetActive(false);
                host.transform.SetParent(owner,false);
                if(file.WithSound)track=new ClipSound();
                player=file.Configure(host,track);
                player.prepareCompleted+=Prepared;
                player.errorReceived+=Failed;
                player.seekCompleted+=Sought;
                player.frameReady+=FirstFrame;
                host.SetActive(true);
                player.Prepare();
            }catch(Exception){
                if(!disposed&&owner)report(choice,false);
                Dispose();
            }
        }

        async void Prepared(VideoPlayer p)
        {
            if(disposed||p!=player)return;
            try{
                if(!Supported(p)){
                    Unavailable();return;
                }
                // For short lead-ins, hold the real X1 print until the video
                // starts. For long lead-ins, decode from a later source frame.
                // Both reach the marked instant at the same 8 s score beat.
                track?.Prepared(p);
                double duration=frames?.Duration??p.length;
                double impact=cue/1000.0;
                if(impact<=0||impact>=duration||(impact>MaxLead&&!p.canSetTime))impact=MaxLead;
                double lead=Math.Min(impact,MaxLead);
                offset=impact-lead;
                SceneStart=(float)(Hit-lead);
                // Keep a marked last frame through the strike. Unmarked short
                // files still return to the card when their own footage ends.
                end=impact<duration?lead+Tail:duration-offset;
                tolerance=Math.Max(.13,1.5/p.frameRate);
                if(p.canSetSkipOnDrop)p.skipOnDrop=false;
                impactAt=impact;
                if(p.canSetTime&&impact<duration){
                    if(frames!=null){
                        var file=source;
                        var sample=file.Sample;
                        if(sample==null){
                            int w=(int)p.width,h=(int)p.height;
                            sample=await Task.Run(()=>ClipStill.Read(file,w,h,impact));
                            if(disposed||player!=p||!owner)return;
                        }
                        if(sample!=null){
                            exact=sample.Upload(final:true);
                            contactAt=sample.Seconds;
                            contactIndex=frames.Closest(contactAt);
                            Prime(p);
                            return;
                        }
                    }
                    sampling=true;
                    requested=frames!=null?frames.Time(frames.Closest(impact)):Math.Min(impact,p.length-.1/p.frameRate);
                    p.Pause();
                    Seek(p,frames?.Inside(requested,p.length)??Math.Min(p.length-.00001,requested+.35/p.frameRate));
                }else Prime(p);
            }catch(Exception){Unavailable();}
        }
        void Prime(VideoPlayer p)
        {
            p.Pause();
            if((sampling||offset>0)&&p.canSetTime)Seek(p,frames?.Inside(offset,p.length)??offset+.35/p.frameRate);
            sampling=false;
            p.Play();
        }
        void Seek(VideoPlayer p,double target)
        {
            track?.Mix(0);
            seeking=true;
            seekDeadline=Time.realtimeSinceStartupAsDouble+.65;
            p.time=target;
        }
        void FirstFrame(VideoPlayer p,long index)
        {
            if(disposed||p!=player||index<0||primed)return;
            try{
                if(sampling){
                    if(!p.texture||Math.Abs(p.time-requested)>(frames!=null?.26:1.5/p.frameRate))return;
                    contact=RenderTexture.GetTemporary(p.texture.width,p.texture.height,0,RenderTextureFormat.ARGB32);
                    var previousTarget=RenderTexture.active;
                    try{Graphics.Blit(p.texture,contact);}
                    finally{RenderTexture.active=previousTarget;}
                    contactIndex=index;
                    contactAt=frames!=null?requested:p.time;
                    Prime(p);
                    return;
                }
                // Some backends dispatch the zero frame before completing the
                // initial seek. Ignore that frame; the source may be minutes long.
                if(offset>0&&Math.Abs(p.time-offset)>tolerance)return;
                p.sendFrameReadyEvents=false;
                p.Pause();
                if(p.canSetSkipOnDrop)p.skipOnDrop=Time.captureFramerate==0||p.frameRate>Time.captureFramerate*1.01;
                primed=true;
                report(source,true);
            }catch(Exception){Unavailable();}
        }
        void Sought(VideoPlayer p){if(p==player)seeking=false;}
        void Failed(VideoPlayer p,string error){if(p==player)Unavailable();}
        void Unavailable()
        {
            if(!disposed&&owner)report(source,false);
            Dispose();
        }

        // The caller fits the native texture inside its rect without cropping.
        // Several IMGUI passes can request the same time in a single update.
        public Texture Frame(float elapsedSinceClipStart,float speed)
        {
            showContact=false;
            try{
                if(sampling&&!disposed&&player&&Time.realtimeSinceStartupAsDouble>=seekDeadline)Prime(player);
                if(!Ready){track?.Mix(0);return null;}
                // Fixed 30 Hz accumulation can land a few microseconds short
                // of the score beat. Starting next update loses a whole frame.
                float t=elapsedSinceClipStart;
                if(t<0&&t>-.00005f)t=0;
                if(!(t>=0&&t<end)){
                    if(player.isPlaying)player.Pause();
                    track?.Mix(0);
                    previous=-1;
                    return null;
                }
                double last=frames?.Last??Math.Max(0,player.length-1/player.frameRate);
                double target=Math.Min(offset+t,last);
                if(tick!=Time.frameCount||previous!=t){
                    bool hold=t==previous||offset+t>=last&&player.time>=last-.55/player.frameRate;
                    if(previous>=0&&t!=previous)halfStep=Math.Min(.05,Math.Abs(t-previous)*.5);
                    previous=t;
                    tick=Time.frameCount;
                    if(player.canSetPlaybackSpeed&&Mathf.Abs(player.playbackSpeed-speed)>.001f)player.playbackSpeed=speed;
                    if(hold){if(player.isPlaying)player.Pause();}
                    else if(!player.isPlaying)player.Play();
                    // Only seek on a discontinuity. A continuous queue of seeks
                    // would starve the decoder, especially during fast replay.
                    double now=Time.realtimeSinceStartupAsDouble;
                    if(seeking&&now>=seekDeadline)seeking=false;
                    if(!seeking&&player.canSetTime&&Math.Abs(player.time-target)>tolerance)Seek(player,target);
                }
                // Play only a live, synchronized stream. The held contact frame
                // by itself must never open the audio gate.
                bool live=!seeking&&player.frame>=0&&Math.Abs(player.time-target)<=tolerance&&player.texture;
                if(track!=null){
                    bool running=live&&player.isPlaying&&Mathf.Abs(player.playbackSpeed-speed)<.001f;
                    float envelope=Mathf.Clamp01(Mathf.Min((t-.06f)/.12f,((float)end-t)/.14f));
                    track.Mix(running?gain*envelope:0);
                }
                // The stage explicitly presents the hit even after a missed beat.
                // Do not pin a sample early when paused just before it.
                // Wait for the stream to catch up before releasing the still.
                double delta=offset+t-impactAt;
                if((contact||exact)&&delta>=-.00005&&(delta<Math.Max(halfStep,.5/player.frameRate)+.00005||seeking||player.time<=contactAt)){
                    showContact=true;
                    return exact?(Texture)exact:contact;
                }
                return live?player.texture:null;
            }catch(Exception){Unavailable();return null;}
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            track?.Mix(0);track=null;
            if(player){
                player.prepareCompleted-=Prepared;
                player.errorReceived-=Failed;
                player.seekCompleted-=Sought;
                player.frameReady-=FirstFrame;
                // Destruction is deferred, so this is also safe in callbacks.
            }
            if(contact)RenderTexture.ReleaseTemporary(contact);
            if(exact)Object.Destroy(exact);
            exact=null;contact=null;source=null;
            if(host)Object.Destroy(host);
            player=null;host=null;
        }
    }
}
