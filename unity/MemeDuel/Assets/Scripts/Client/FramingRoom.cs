using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static MemeDuel.G;
using static MemeDuel.Swatch;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    // Until edited, display the saved square unchanged. A draft then uses one
    // 600 px render target for both previews and Save. The grid stays in the GUI.
    internal sealed class FramingSession:IDisposable
    {
        readonly Prints prints;
        public readonly int id;
        public readonly string code,title;
        public readonly bool originalAvailable;
        public Texture2D source {get;private set;}
        public Texture2D basePrint {get;private set;}
        public RenderTexture proof {get;private set;}
        public Crop crop {get;private set;}
        readonly Material tool;
        Texture2D savedSquare;
        Vector4 edgeTone;
        byte[] original;
        Crop baseline;
        readonly List<Crop> history=new List<Crop>();
        int cursor=-1;
        public bool SourceReady=>source!=null;
        public bool HasAlpha {get;private set;}
        public bool SourceLost {get;private set;}
        public bool CanUndo=>cursor>0;
        public bool CanRedo=>cursor+1<history.Count;
        static bool Identity(Crop c)=>c.source=="print"&&c.x==0&&c.y==0&&c.scale==1;
        public bool Default=>Identity(crop);
        public bool Dirty=>(!(Default&&Identity(baseline))&&!Same(baseline,crop))||(prints.NeedsRepair(id)&&SourceReady);
        public bool Legacy=>crop.fill==Crop.Legacy;
        // Retain exactly what the player saved until their first change, even
        // when an old source is no longer available or has been reframed in a patch.
        public Texture Preview=>savedSquare&&Same(crop,baseline)?savedSquare:SourceReady?(Texture)proof:null;
        public bool HasGap=>SourceReady&&(Extent.x+.00001f<1+2*Mathf.Abs(crop.x)||Extent.y+.00001f<1+2*Mathf.Abs(crop.y));
        public string Background=>Legacy?"Bỏ mờ cũ":!HasAlpha&&crop.fill==Crop.Auto?"Nền tự động":crop.light?"Nền sáng":"Nền tối";
        public bool IsWaiting=>!SourceReady&&!Preview&&prints.Unavailable(id);
        public bool Supplied=>!prints.Unavailable(id);
        internal static float CoverRatio(int w,int h)=>Mathf.Max(w,h)/(float)Mathf.Min(w,h);
        public float Cover=>SourceReady?CoverRatio(source.width,source.height):1;
        public bool CanCover=>SourceReady&&Cover<=16;
        public float CroppedPercent
        {
            get{
                if(!SourceReady)return 0;
                float Kept(float length,float shift)=>Mathf.Clamp01((Mathf.Min(.5f,shift+length/2)-Mathf.Max(-.5f,shift-length/2))/length);
                var size=Extent;
                float outside=100*(1-Kept(size.x,crop.x)*Kept(size.y,crop.y));
                return outside<.0001f?0:outside;
            }
        }
        public string SourceLabel=>crop.IsPrivate?"Ảnh riêng":crop.source=="full"?"Ảnh gốc":Supplied?"Bản in":"Chờ ảnh";
        public Vector2 Extent=>SourceReady?new Vector2(source.width,source.height)*(crop.scale/Mathf.Max(source.width,source.height)):Vector2.zero;
        public Vector2 Offset=>new Vector2(crop.x,crop.y);
        static bool Same(Crop a,Crop b)=>a!=null&&b!=null&&a.source==b.source&&a.light==b.light&&a.fill==b.fill
            &&a.cover==b.cover&&a.x==b.x&&a.y==b.y&&a.scale==b.scale;
        public FramingSession(Prints library,Entry entry,int selected)
        {
            id=selected;prints=library;code=entry.original.code;title=entry.Name;
            originalAvailable=Supplied&&File.Exists(prints.BuiltIn(id,true));
            try{
                var shader=Resources.Load<Shader>("Studio/Reframe");
                if(!shader||!shader.isSupported)throw new NotSupportedException("Máy chưa hỗ trợ xem trước ảnh.");
                tool=new Material(shader);
                proof=new RenderTexture(Prints.Edge,Prints.Edge,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
                    {filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,name="Meme Duel • Proof"};
                if(!proof.Create())throw new IOException("Không đủ bộ nhớ để mở khung ảnh.");
                var path=Path.Combine(Application.streamingAssetsPath,"Print",code+".jpg");
                basePrint=ImageFile.Open(ImageFile.Read(path));
                baseline=prints.Frame(id);
                savedSquare=prints.SavedSquare(id);
                Revert();
            }catch{Dispose();throw;}
        }
        public void Dispose()
        {
            if(tool)Object.Destroy(tool);
            if(source)Object.Destroy(source);
            if(basePrint)Object.Destroy(basePrint);
            if(savedSquare)Object.Destroy(savedSquare);
            if(proof){proof.Release();Object.Destroy(proof);}
            original=null;source=null;proof=null;basePrint=null;
        }
        void LoadSource(Crop next,byte[] custom)
        {
            var bytes=custom??prints.SourceBytes(id,next);
            if(bytes==null&&next.IsSaved)throw new InvalidDataException("Không còn ảnh nguồn.");
            ImageFile.Palette palette=default;
            var tex=bytes==null?null:ImageFile.Editing(bytes,out palette);
            HasAlpha=palette.transparent;edgeTone=palette.tone;SourceLost=false;
            if(source)Object.Destroy(source);
            source=tex;
            original=next.IsPrivate?bytes:null;
            crop=next.Copy();
            if(custom!=null&&HasAlpha)crop.light=palette.light;
            history.Clear();cursor=-1;
            if(next.IsSaved&&savedSquare&&Legacy){
                // The packaged original may have changed dimensions since v2.
                // Do not move the old selection just by opening this screen.
                Render();Mark();return;
            }
            if(crop.cover){
                if(CanCover)crop.scale=Mathf.Max(Cover,crop.scale);
                else crop.cover=false;
            }
            Position(Offset);Mark();
        }
        public void BuiltIn(bool full)
        {
            if(full&&!originalAvailable)throw new InvalidDataException("Chưa xác minh được ảnh gốc của lá này.");
            LoadSource(new Crop{id=baseline.id,source=full?"full":"print",fill=Crop.Auto,light=full&&prints.LightBackground(id)},null);
        }
        public void Import(string file)
        {
            if(string.IsNullOrWhiteSpace(file))throw new IOException("Hãy chọn tệp ảnh trên máy.");
            file=file.Trim().Trim('"');
            if(!Path.IsPathRooted(file)||file.StartsWith(@"\\",StringComparison.Ordinal)||file.StartsWith("//",StringComparison.Ordinal))
                throw new IOException("Dùng đường dẫn đầy đủ tới tệp lưu trên máy.");
            var bytes=ImageFile.Read(Path.GetFullPath(file));
            LoadSource(new Crop{id=baseline.id,source=ImageFile.Hash(bytes),fill=Crop.Auto},bytes);
        }
        public void Revert()
        {
            try{LoadSource(baseline,null);}
            catch(Exception e) when(baseline.IsSaved&&(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException)){
                if(source)Object.Destroy(source);
                source=null;original=null;HasAlpha=false;SourceLost=true;
                crop=baseline.Copy();history.Clear();cursor=-1;Mark();
            }
        }
        public void Backdrop()
        {
            if(!SourceReady)return;
            if(Legacy)crop.fill=Crop.Auto;
            else if(HasAlpha)crop.light=!crop.light;
            else if(crop.fill==Crop.Auto){crop.fill=Crop.Plain;crop.light=true;}
            else if(crop.light)crop.light=false;
            else crop.fill=Crop.Auto;
            Render();Mark();
        }
        public void Mark()
        {
            if(cursor>=0&&Same(history[cursor],crop))return;
            if(CanRedo)history.RemoveRange(cursor+1,history.Count-cursor-1);
            history.Add(crop.Copy());
            if(history.Count>80)history.RemoveAt(0);
            cursor=history.Count-1;
        }
        public void Undo(int step)
        {
            cursor=Mathf.Clamp(cursor+step,0,history.Count-1);
            crop=history[cursor].Copy();Render();
        }
        public void Position(Vector2 next)
        {
            if(!SourceReady)return;
            // Leave room for the user to deliberately extend a margin. Always keep part
            // of both source axes inside the square, even at extreme aspect ratios.
            var box=Extent;
            float dx=Mathf.Min(8f,.5f+box.x*.5f-Mathf.Min(.21f,box.x));
            float dy=Mathf.Min(8f,.5f+box.y*.5f-Mathf.Min(.21f,box.y));
            if(crop.cover){
                dx=Mathf.Max(0,(box.x-1)*.5f);
                dy=Mathf.Max(0,(box.y-1)*.5f);
            }
            crop.x=Mathf.Clamp(next.x,-dx,dx);
            crop.y=Mathf.Clamp(next.y,-dy,dy);
            Render();
        }
        public void Shift(float x,float y){Position(Offset+new Vector2(x,y)/Prints.Edge);Mark();}
        public void Zoom(float scale,Vector2 anchor)
        {
            if(!SourceReady)return;
            scale=Mathf.Clamp(scale,crop.cover?Cover:.5f,16);
            var next=anchor+(Offset-anchor)*(scale/crop.scale);
            crop.scale=scale;Position(next);
        }
        public void Fit(bool cover)
        {
            if(!SourceReady||cover&&!CanCover)return;
            if(Legacy)crop.fill=Crop.Auto;
            crop.cover=cover;
            crop.scale=cover?Cover:1;
            Position(Vector2.zero);Mark();
        }
        public void Unlock()
        {
            if(!SourceReady||!crop.cover)return;
            crop.cover=false;Mark();
        }
        public void Render()
        {
            if(!SourceReady)return;
            if(!proof.IsCreated()&&!proof.Create())throw new IOException("Không mở được bản xem trước.");
            var before=RenderTexture.active;
            var srgb=GL.sRGBWrite;
            try{
                var extent=Extent;
                tool.SetFloat("_Light",crop.light?1:0);
                tool.SetFloat("_Fill",Legacy?Crop.Legacy:HasAlpha?Crop.Plain:crop.fill);
                tool.SetVector("_Tone",edgeTone);
                tool.SetVector("_Sheet",new Vector4(extent.x,extent.y,crop.x,-crop.y));
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,proof,tool);
            }finally{RenderTexture.active=before;GL.sRGBWrite=srgb;}
        }
        public byte[] Capture()
        {
            if(savedSquare&&Same(crop,baseline))return ImageFile.LoadBlob(baseline.output,false);
            if(!SourceReady)throw new IOException("Hãy chọn một ảnh trước khi lưu.");
            Render();
            var before=RenderTexture.active;
            Texture2D print=null;
            try{
                RenderTexture.active=proof;
                print=new Texture2D(Prints.Edge,Prints.Edge,TextureFormat.RGB24,false,false);
                print.ReadPixels(new Rect(0,0,Prints.Edge,Prints.Edge),0,0,false);
                return print.EncodeToPNG();
            }finally{RenderTexture.active=before;if(print)Object.Destroy(print);}
        }
        public void Commit()
        {
            if(Default)prints.Commit(id,null,null,null);
            else prints.Commit(id,crop,original,Capture());
            if(savedSquare)Object.Destroy(savedSquare);
            savedSquare=null;
            baseline=prints.Frame(id);
        }
    }

    internal sealed partial class DuelClient
    {
        FramingSession framer;
        bool movingImage,movingZoom,thirds=true,picking;
        Vector2 grabAt,grabOffset;
        void OpenFraming(int id)
        {
            if(id<0||id>=db.cards.Length)return;
            try{
                framer?.Dispose();
                framer=new FramingSession(prints,db.cards[id],id);
                movingImage=movingZoom=picking=false;
                Change(Place.Framing);
                if(prints.NeedsRepair(id)&&framer.SourceReady)Tell("Bản ảnh đã căn bị thiếu. Lưu lại để khôi phục từ ảnh nguồn.",6);
                else if(framer.SourceLost)Tell("Thiếu tệp nguồn. Chọn lại tệp để căn hoặc đặt lại bản in. Ảnh cũ được giữ đến khi bạn lưu.",6);
            }catch(Exception e){if(isAudit)throw;Tell("Chưa mở được khung ảnh. "+e.Message);}
        }
        void FinishDrag()
        {
            CancelCarry();StopFieldDrag();prints?.ReleaseInspection();
            if(movingImage||movingZoom)framer?.Mark();
            movingImage=movingZoom=dragCue=false;
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused){
                ConcealRoomCodes();
                // Only an external focus change in an unattended QA window is
                // unrelated to its scripted pointer. The real game cancels.
                if(!isAudit||!G.Probe.HasValue)FinishDrag();
                clipDraft?.Pause();stage?.MixClip(0);
            }
        }
        void LeaveFraming()
        {
            FinishDrag();
            if(framer!=null&&framer.Dirty)Pop(Overlay.LeaveFraming);
            else CloseFraming();
        }
        void CloseFraming()
        {
            movingImage=movingZoom=false;
            framer?.Dispose();framer=null;
            Change(Place.Library);
        }
        void SaveFraming()
        {
            try{
                bool cleared=framer.Default;
                var code=framer.code;
                framer.Commit();
                CloseFraming();
                Tell(cleared?"Đã trả "+code+" về bản đi kèm.":"Đã lưu ảnh của "+code+" trên máy này.");
            }catch(Exception ex){Tell("Chưa lưu được ảnh. "+ex.Message);}
        }
        void TryFrame(Action change)
        {
            try{change();}
            catch(Exception e){Tell("Không thể dùng ảnh này. "+e.Message);}
        }
        IEnumerator PickPicture()
        {
            picking=true;
            yield return null;
            var draft=framer;
            try{
                if(draft!=null&&!isAudit){
                    string file=ImageFile.Choose(draft.code);
                    if(file!=null)draft.Import(file);
                }
            }catch(Exception e){Tell("Chưa chọn được tệp. "+e.Message);}
            finally{picking=false;}
        }
        void FrameKeys()
        {
            if(framer==null||picking||movingImage||movingZoom)return;
            bool ctrl=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
            bool shift=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
            if(ctrl&&Input.GetKeyDown(KeyCode.S)&&framer.Dirty){SaveFraming();return;}
            if(ctrl&&Input.GetKeyDown(KeyCode.Z)){framer.Undo(shift?1:-1);return;}
            if(ctrl&&Input.GetKeyDown(KeyCode.Y)){framer.Undo(1);return;}
            if(!framer.SourceReady)return;
            int px=shift?10:1;
            if(Input.GetKeyDown(KeyCode.RightArrow))framer.Shift(px,0);
            if(Input.GetKeyDown(KeyCode.LeftArrow))framer.Shift(-px,0);
            if(Input.GetKeyDown(KeyCode.UpArrow))framer.Shift(0,-px);
            if(Input.GetKeyDown(KeyCode.DownArrow))framer.Shift(0,px);
            if(Input.GetKeyDown(KeyCode.G))thirds=!thirds;
            bool plus=Input.GetKeyDown(KeyCode.Equals)||Input.GetKeyDown(KeyCode.KeypadPlus);
            if(plus||Input.GetKeyDown(KeyCode.Minus)||Input.GetKeyDown(KeyCode.KeypadMinus)){
                framer.Zoom(framer.crop.scale*(plus?1.06f:1/1.06f),Vector2.zero);framer.Mark();
            }
        }
        void DragFrame(Rect editor,Rect zoom)
        {
            var e=Event.current;
            if(e.type==EventType.Ignore || G.Block){FinishDrag();return;}
            if(!framer.SourceReady||picking)return;
            if(e.type==EventType.ScrollWheel&&Hot(editor)){
                var anchor=(Mouse-editor.center)/editor.width;
                framer.Zoom(framer.crop.scale*Mathf.Pow(2f,-e.delta.y*.043f),anchor);
                framer.Mark();e.Use();return;
            }
            if(e.type==EventType.MouseDown&&e.button==0){
                if(Hot(editor)){
                    movingImage=true;grabAt=Mouse;grabOffset=framer.Offset;e.Use();
                }else if(Hot(zoom)){movingZoom=true;}
            }
            if(!movingImage&&!movingZoom)return;
            if(e.type==EventType.MouseUp){
                FinishDrag();
                e.Use();return;
            }
            if(e.type!=EventType.MouseDrag&&e.type!=EventType.MouseDown)return;
            if(movingImage)framer.Position(grabOffset+(Mouse-grabAt)/editor.width);
            else if(movingZoom){
                float min=framer.crop.cover?framer.Cover:.5f;
                framer.Zoom(min*Mathf.Pow(16/min,Mathf.InverseLerp(zoom.x,zoom.xMax,Mouse.x)),Vector2.zero);
            }
            e.Use();
        }
        void FrameScale(float factor)
        {
            framer.Zoom(framer.crop.scale*factor,Vector2.zero);
            framer.Mark();
        }
        void DrawFraming()
        {
            var f=framer;
            if(f==null){Change(Place.Library);return;}
            DarkBackdrop();
            if(Arrow(R(49,40,51,50),-1)){LeaveFraming();return;}
            Text(R(121,24,225,78),"CĂN ẢNH",35,Ivory,Face.Smash);
            Box(R(337,45,2,40),Thin);
            Text(R(367,40,130,47),f.code,24,Mint,Face.Bold);
            Text(R(491,32,698,61),f.title,22,Pale,Face.Bold,TextAnchor.MiddleLeft,false,14);
            Right(R(1203,40,340,46),f.Dirty?"CÓ THAY ĐỔI CHƯA LƯU":"CHỈ LƯU TRÊN MÁY NÀY",15,f.Dirty?Sun:Mute,Face.Bold);
            Box(R(49,109,1499,2),Thin);
            Text(R(50,122,272,41),"KHUNG ẢNH   /   600 × 600",15,Ivory,Face.Bold);
            var canvas=R(50,172,600,600);
            var zoom=R(788,428,207,51);
            DragFrame(canvas,zoom);
            bool ready=f.SourceReady;
            if(ready){
                if(!f.proof.IsCreated())f.Render();
                Right(R(320,122,330,41),f.SourceLabel+"    "+f.source.width+" × "+f.source.height,16,Mint);
            }
            Border(Inset(canvas,-3),Ink,movingImage?Sun:ready?Mint:Steel,0,3);
            if(f.Preview){
                Picture(canvas,f.Preview);
                if(ready&&(thirds||movingImage)){
                    for(int i=1;i<=2;i++){
                        float offset=i*canvas.width/3;
                        Box(R(canvas.x+offset-1,canvas.y,3,canvas.height),C(0x0a0d2b,.36f));
                        Box(R(canvas.x,canvas.y+offset-1,canvas.width,3),C(0x0a0d2b,.36f));
                        Box(R(canvas.x+offset,canvas.y,1,canvas.height),C(0xffffff,.78f));
                        Box(R(canvas.x,canvas.y+offset,canvas.width,1),C(0xffffff,.78f));
                    }
                }
            }else{
                Picture(R(276,308,143,143),Tile("duo"),Alpha(Ivory,.69f));
                Mid(R(68,489,564,49),"CHỜ ẢNH CỦA BẠN",28,Sun,Face.Smash);
                Mid(R(68,551,564,42),"Chọn tệp trên máy để xem thử trong khung.",17,Pale,Face.Plain);
            }
            float outside=f.CroppedPercent;
            string fraction=outside>99?"Trên 99%":outside<1?"Dưới 1%":Mathf.RoundToInt(outside)+"%";
            string instructions=f.SourceLost?"Thiếu ảnh nguồn. Chọn lại tệp để chỉnh. Bản đã lưu vẫn giữ nguyên.":
                !ready?"Bạn vẫn có thể chơi lá này. Mỗi ảnh được lưu riêng theo mã lá và chỉ hiển thị trên máy này.":
                f.Legacy?"Bản cũ vẫn giữ nguyên. Chọn “Bỏ mờ cũ” để đổi nền, rồi nhấn Ctrl + Z nếu muốn quay lại.":
                !f.CanCover?"Ảnh quá dài để lấp khung ở mức 16×. Dùng Trọn ảnh hoặc chọn tệp có khung hình gần vuông hơn.":
                outside>0?(f.crop.cover?"Đã khóa mép. ":"")+fraction+" ảnh nằm ngoài khung. Kéo để căn lại hoặc chọn Trọn ảnh nếu thiếu chữ.":
                "Kéo để di chuyển, lăn chuột để thu phóng. Phím mũi tên dịch 1 px, giữ Shift để dịch 10 px.";
            Para(R(50,790,603,76),instructions,17,Pale,Face.Plain,15);

            Border(R(683,144,418,627),Panel,Thin,14,2);
            Text(R(711,164,230,35),"ẢNH NGUỒN",15,Mint,Face.Bold);
            Right(R(913,164,159,35),f.SourceLabel,16,Ivory);
            if(Button(R(710,211,174,46),"Bản in",null,f.Supplied,16))TryFrame(()=>f.BuiltIn(false));
            if(Button(R(897,211,175,46),"Ảnh gốc",null,f.originalAvailable,16))TryFrame(()=>f.BuiltIn(true));
            if(Button(R(710,271,174,48),"Chọn tệp…",Mint,!picking,17))StartCoroutine(PickPicture());
            if(Button(R(897,271,175,48),"Dán đường dẫn",null,!picking,16)){
                if(!isAudit)TryFrame(()=>framer.Import(GUIUtility.systemCopyBuffer));
            }
            Text(R(712,324,361,40),"JPG, PNG, WebP    /    Tối đa 32 MB",15,Mute);
            Box(R(711,374,359,1),Thin);
            Text(R(711,386,178,36),"THU PHÓNG",15,Mint,Face.Bold);
            Right(R(886,379,183,46),ready?(f.crop.scale*100).ToString("0.#")+" %":"—",24,Ivory,Face.Bold);
            float minimum=f.crop.cover?f.Cover:.5f;
            if(Button(R(710,430,53,46),"−",null,ready&&f.crop.scale>minimum,26))FrameScale(1/1.08f);
            if(Button(R(1020,430,52,46),"+",null,ready&&f.crop.scale<16,25))FrameScale(1.08f);
            float u=!ready?0:minimum>=16?1:Mathf.Clamp01(Mathf.Log(f.crop.scale/minimum,16/minimum));
            Box(R(zoom.x,450,zoom.width,7),Steel,3);
            Box(R(zoom.x,450,zoom.width*u,7),Mint,3);
            Border(R(zoom.x+zoom.width*u-9,444,19,19),ready?Ivory:Mute,movingZoom?Sun:Ink,10,2);
            if(Button(R(710,494,174,45),"Trọn ảnh",null,ready,16))f.Fit(false);
            if(Button(R(897,494,175,45),f.crop.cover?"Mở khóa mép":"Lấp khung",null,f.CanCover,16)){
                if(f.crop.cover)f.Unlock();else f.Fit(true);
            }
            if(Button(R(710,554,174,45),"Căn giữa",null,ready,16)){f.Position(Vector2.zero);f.Mark();}
            if(Button(R(897,554,175,45),thirds?"Ẩn lưới":"Hiện lưới",null,ready,16))thirds=!thirds;
            string delta="X   "+Mathf.RoundToInt(f.crop.x*600)+" px     Y   "+Mathf.RoundToInt(f.crop.y*600)+" px";
            bool background=ready&&(f.HasAlpha||f.HasGap||f.Legacy);
            Text(R(713,609,background?205:358,42),delta,16,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,12);
            if(background&&Button(R(921,609,151,41),f.Background,f.Legacy?Mint:null,true,15))f.Backdrop();
            Box(R(711,658,359,1),Thin);
            if(Button(R(710,681,174,48),"Hoàn tác",null,f.CanUndo,16))f.Undo(-1);
            if(Button(R(897,681,175,48),"Làm lại",null,f.CanRedo,16))f.Undo(1);
            if(Button(R(683,794,201,54),"Như đã lưu",null,f.Dirty,16))TryFrame(f.Revert);
            if(Button(R(900,794,201,54),"Đặt lại",null,!f.Default,16))TryFrame(()=>f.BuiltIn(false));

            Mid(R(1140,122,401,41),"XEM TRƯỚC TRÊN LÁ BÀI",15,Ivory);
            float w=365,k=w/Prints.FaceW;
            var card=R(1157,173,w,k*Prints.FaceH);
            Box(R(card.x+9,card.y+11,w,card.height),C(0x00041d,.7f),18);
            Picture(card,f.basePrint);
            if(f.Preview)Picture(R(card.x+Prints.OffsetX*k,card.y+(Prints.FaceH-Prints.Edge-Prints.OffsetY)*k,Prints.Edge*k,Prints.Edge*k),f.Preview);
            if(Button(R(1135,793,410,59),!f.Dirty?"CHƯA CÓ THAY ĐỔI":f.Default?"KHÔI PHỤC BẢN IN":"LƯU ẢNH",Sun,f.Dirty,22,true)){SaveFraming();return;}
            Mid(R(1135,856,410,29),"Ctrl + S để lưu   /   Esc để quay lại",14,Mute,Face.Plain);
        }
    }
}
