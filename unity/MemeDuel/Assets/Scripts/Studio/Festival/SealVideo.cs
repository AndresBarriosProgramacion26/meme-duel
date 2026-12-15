using System;
using static MemeDuel.SealSource;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    // Optional, silent, local footage. The normal six cards are always available
    // while the OS decoder starts, seeks or fails. This object owns no card art.
    internal sealed class SealVideo : IDisposable
    {
        public const float Earliest=2.8f;
        readonly Transform owner;
        GameObject host;
        VideoPlayer player;
        bool started,disposed,primed,seeking;
        int tick=-1;
        float previous=-1;
        double offset,end,tolerance,seekDeadline;
        int cue;
        ClipTimes frames;
        SealSource source;
        Texture2D exact;
        // One unmodified frame at native resolution. A 60 fps clip shown at
        // 30 fps can otherwise skip precisely the chosen frame of the punch.
        RenderTexture contact;
        double impactAt,contactAt,requested;
        long contactIndex;
        bool sampling,showContact;
        double halfStep;
        public bool Matched=>showContact&&(contact||exact);

        public SealVideo(Transform owner){this.owner=owner;}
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
                if(disposed||!owner||file==null)return;
                cue=file.Cue();frames=file.Times;source=file;
                host=new GameObject("X1");
                host.SetActive(false);
                host.transform.SetParent(owner,false);
                player=file.Configure(host);
                player.prepareCompleted+=Prepared;
                player.errorReceived+=Failed;
                player.seekCompleted+=Sought;
                player.frameReady+=FirstFrame;
                host.SetActive(true);
                player.Prepare();
            }catch(Exception){Dispose();}
        }

        async void Prepared(VideoPlayer p)
        {
            if(disposed||p!=player)return;
            try{
                if(!Supported(p)){
                    Dispose();return;
                }
                // For short lead-ins, hold the real X1 print until the video
                // starts. For long lead-ins, decode from a later source frame.
                // Both reach the marked instant at the same 8 s score beat.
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
            }catch(Exception){Dispose();}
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
            }catch(Exception){Dispose();}
        }
        void Sought(VideoPlayer p){if(p==player)seeking=false;}
        void Failed(VideoPlayer p,string error){if(p==player)Dispose();}

        // The caller fits the native texture inside its rect without cropping.
        // Several IMGUI passes can request the same time in a single update.
        public Texture Frame(float elapsedSinceClipStart,float speed)
        {
            showContact=false;
            try{
                if(sampling&&!disposed&&player&&Time.realtimeSinceStartupAsDouble>=seekDeadline)Prime(player);
                if(!Ready)return null;
                // Fixed 30 Hz accumulation can land a few microseconds short
                // of the score beat. Starting next update loses a whole frame.
                float t=elapsedSinceClipStart;
                if(t<0&&t>-.00005f)t=0;
                if(!(t>=0&&t<end)){
                    if(player.isPlaying)player.Pause();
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
                // Keep the chosen sample at the hit. Resume the stream only
                // when it has advanced past this frame, never rewind a punch.
                double delta=offset+t-impactAt;
                if((contact||exact)&&delta>=-halfStep-.00005&&(delta<Math.Max(halfStep,.5/player.frameRate)+.00005||seeking||player.time<=contactAt)){
                    showContact=true;
                    return exact?(Texture)exact:contact;
                }
                if(seeking||player.frame<0||!(Math.Abs(player.time-target)<=tolerance))return null;
                return player.texture;
            }catch(Exception){Dispose();return null;}
        }

        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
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
