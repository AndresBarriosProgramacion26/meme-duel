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
    // A draft is independent of the live library until Save. The same 600 px render
    // target feeds both previews and the stored square. The grid is a GUI overlay.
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
        byte[] original;
        Crop baseline;
        readonly List<Crop> history=new List<Crop>();
        int cursor=-1;
        public bool SourceReady=>source!=null;
        public bool HasAlpha {get;private set;}
        public bool SourceLost {get;private set;}
        public bool CanUndo=>cursor>0;
        public bool CanRedo=>cursor+1<history.Count;
        public bool Default=>crop.source=="print"&&crop.x==0&&crop.y==0&&crop.scale==1;
        public bool Dirty=>!Same(baseline,crop)||prints.NeedsRepair(id)&&SourceReady;
        public bool IsWaiting=>!SourceReady && prints.Unavailable(id);
        public bool Supplied=>!prints.Unavailable(id);
        public float Cover=>SourceReady?Mathf.Min(16,Mathf.Max(source.width,source.height)/(float)Mathf.Min(source.width,source.height)):1;
        public string SourceLabel=>crop.IsPrivate?"Ảnh riêng":crop.source=="full"?"Ảnh gốc":Supplied?"Bản in":"Chờ ảnh";
        public Vector2 Extent=>SourceReady?new Vector2(source.width,source.height)*(crop.scale/Mathf.Max(source.width,source.height)):Vector2.zero;
        public Vector2 Offset=>new Vector2(crop.x,crop.y);
        static bool Same(Crop a,Crop b)=>a!=null&&b!=null&&a.source==b.source&&a.light==b.light&&a.x==b.x&&a.y==b.y&&a.scale==b.scale;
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
                try{LoadSource(baseline,null);}
                catch(Exception e) when(baseline.IsSaved&&(e is IOException||e is InvalidDataException)){
                    BuiltIn(false);
                    SourceLost=true;
                }
            }catch{Dispose();throw;}
        }
        public void Dispose()
        {
            if(tool)Object.Destroy(tool);
            if(source)Object.Destroy(source);
            if(basePrint)Object.Destroy(basePrint);
            if(proof){proof.Release();Object.Destroy(proof);}
            original=null;source=null;proof=null;basePrint=null;
        }
        void LoadSource(Crop next,byte[] custom)
        {
            var bytes=custom??prints.SourceBytes(id,next);
            bool alpha=false;
            var tex=bytes==null?null:ImageFile.Editing(bytes,out alpha);
            HasAlpha=alpha;SourceLost=false;
            if(source)Object.Destroy(source);
            source=tex;
            original=next.IsPrivate?bytes:null;
            crop=next.Copy();
            history.Clear();cursor=-1;
            Position(Offset);Mark();
        }
        public void BuiltIn(bool full)
        {
            if(full&&!originalAvailable)throw new InvalidDataException("Chưa xác minh được ảnh gốc của lá này.");
            LoadSource(new Crop{id=baseline.id,source=full?"full":"print",light=full&&prints.LightBackground(id)},null);
        }
        public void Import(string file)
        {
            if(string.IsNullOrWhiteSpace(file))throw new IOException("Hãy chọn tệp ảnh trên máy.");
            file=file.Trim().Trim('"');
            if(!Path.IsPathRooted(file)||file.StartsWith(@"\\",StringComparison.Ordinal)||file.StartsWith("//",StringComparison.Ordinal))
                throw new IOException("Dùng đường dẫn đầy đủ tới tệp lưu trên máy.");
            var bytes=ImageFile.Read(Path.GetFullPath(file));
            LoadSource(new Crop{id=baseline.id,source=ImageFile.Hash(bytes)},bytes);
        }
        public void Revert()=>LoadSource(baseline,null);
        public void Backdrop(){if(!HasAlpha)return;crop.light=!crop.light;Render();Mark();}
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
            crop.x=Mathf.Clamp(next.x,-dx,dx);
            crop.y=Mathf.Clamp(next.y,-dy,dy);
            Render();
        }
        public void Shift(float x,float y){Position(Offset+new Vector2(x,y)/Prints.Edge);Mark();}
        public void Zoom(float scale,Vector2 anchor)
        {
            if(!SourceReady)return;
            scale=Mathf.Clamp(scale,.5f,16);
            var next=anchor+(Offset-anchor)*(scale/crop.scale);
            crop.scale=scale;Position(next);
        }
        public void Fit(bool cover)
        {
            if(!SourceReady)return;
            crop.scale=cover?Cover:1;
            Position(Vector2.zero);Mark();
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
                tool.SetVector("_Sheet",new Vector4(extent.x,extent.y,crop.x,-crop.y));
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                Graphics.Blit(source,proof,tool);
            }finally{RenderTexture.active=before;GL.sRGBWrite=srgb;}
        }
        public byte[] Capture()
        {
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
                else if(framer.SourceLost)Tell("Không tìm thấy nguồn cũ. Chọn lại ảnh hoặc khôi phục bản in. Ảnh đang dùng vẫn được giữ đến khi bạn lưu.",6);
            }catch(Exception e){if(isAudit)throw;Tell("Chưa mở được khung ảnh. "+e.Message);}
        }
        void FinishDrag()
        {
            if(movingImage||movingZoom)framer?.Mark();
            movingImage=movingZoom=false;
        }
        void OnApplicationFocus(bool focused)
        {
            if(!focused)FinishDrag();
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
            else if(movingZoom)framer.Zoom(.5f*Mathf.Pow(32f,Mathf.InverseLerp(zoom.x,zoom.xMax,Mouse.x)),Vector2.zero);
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
            if(ready){
                Picture(canvas,f.proof);
                if(thirds||movingImage){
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
            Para(R(50,790,603,76),ready?
                "Kéo để di chuyển, lăn chuột để thu phóng. Phím mũi tên dịch 1 px, giữ Shift để dịch 10 px.":
                "Bạn vẫn có thể chơi lá này. Mỗi tệp được lưu riêng theo mã lá và chỉ hiển thị trên máy này.",17,Pale,Face.Plain,15);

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
            if(Button(R(710,430,53,46),"−",null,ready&&f.crop.scale>.5f,26))FrameScale(1/1.08f);
            if(Button(R(1020,430,52,46),"+",null,ready&&f.crop.scale<16,25))FrameScale(1.08f);
            float u=ready?Mathf.Clamp01(Mathf.Log(f.crop.scale*2,32)):0;
            Box(R(zoom.x,450,zoom.width,7),Steel,3);
            Box(R(zoom.x,450,zoom.width*u,7),Mint,3);
            Border(R(zoom.x+zoom.width*u-9,444,19,19),ready?Ivory:Mute,movingZoom?Sun:Ink,10,2);
            if(Button(R(710,494,174,45),"Trọn ảnh",null,ready,16))f.Fit(false);
            if(Button(R(897,494,175,45),"Lấp khung",null,ready,16))f.Fit(true);
            if(Button(R(710,554,174,45),"Căn giữa",null,ready,16)){f.Position(Vector2.zero);f.Mark();}
            if(Button(R(897,554,175,45),thirds?"Ẩn lưới":"Hiện lưới",null,ready,16))thirds=!thirds;
            string delta="X   "+Mathf.RoundToInt(f.crop.x*600)+" px     Y   "+Mathf.RoundToInt(f.crop.y*600)+" px";
            Text(R(713,609,f.HasAlpha?210:358,42),delta,16,Ivory,Face.Bold,TextAnchor.MiddleLeft,false,12);
            if(f.HasAlpha&&Button(R(930,609,142,41),f.crop.light?"Nền sáng":"Nền tối",null,true,15))f.Backdrop();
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
            if(ready)Picture(R(card.x+Prints.OffsetX*k,card.y+(Prints.FaceH-Prints.Edge-Prints.OffsetY)*k,Prints.Edge*k,Prints.Edge*k),f.proof);
            if(Button(R(1135,793,410,59),!f.Dirty?"CHƯA CÓ THAY ĐỔI":f.Default?"KHÔI PHỤC BẢN IN":"LƯU ẢNH",Sun,f.Dirty,22,true)){SaveFraming();return;}
            Mid(R(1135,856,410,29),"Ctrl + S để lưu   /   Esc để quay lại",14,Mute,Face.Plain);
        }
    }
}
