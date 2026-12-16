using System;
using System.IO;
using System.Collections;
using UnityEngine;

namespace MemeDuel
{
    internal sealed partial class DuelClient
    {
        static void Verify(bool works,string test)
        {
            if(!works)throw new InvalidOperationException("QA • "+test);
        }
        static Color32[] FramePixels(byte[] bytes)
        {
            var tex=ImageFile.Open(bytes,true);
            try{
                Verify(tex.width==Prints.Edge&&tex.height==Prints.Edge,"600 square");
                return tex.GetPixels32();
            }finally{Destroy(tex);}
        }
        static void CheckMargins(FramingSession edit,bool vertical)
        {
            Verify(!edit.Legacy&&!edit.HasAlpha&&edit.HasGap&&edit.CroppedPercent==0,"full source retained");
            int w=Prints.Edge;
            var source=edit.Capture();
            var a=FramePixels(source);
            edit.Backdrop();var b=FramePixels(edit.Capture());
            var tones=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<w;i++){
                int at=vertical?i*w:i;
                var px=a[at];
                tones.Add((px.r<<16)|(px.g<<8)|px.b);
                Verify(b[at].r>=245&&b[at].g>=246&&b[at].b>=250,"opaque manual matte");
                // Check the centreline inside the original on both axes.
                int middle=vertical?at+w/2:at+w*w/2;
                Verify(a[middle].Equals(b[middle]),"background never overlaps the original");
            }
            Verify(tones.Count<=24,"outside source has flat tones, not repeated pixels");
            edit.Undo(-1);
            Verify(ImageFile.Hash(source)==ImageFile.Hash(edit.Capture()),"automatic colour undo");
            edit.Fit(true);
            edit.Position(new Vector2(2,-2));
            edit.Zoom(.5f,new Vector2(.5f,.5f));
            Verify(edit.crop.cover&&!edit.HasGap&&edit.CroppedPercent>0,"lock prevents gaps on pan and zoom");
            edit.Unlock();edit.Shift(120,120);
            Verify(!edit.crop.cover&&edit.HasGap,"manual free positioning");
            edit.Fit(false);
            Verify(edit.Offset==Vector2.zero&&edit.crop.scale==1&&edit.CroppedPercent==0,"reset to fit");
        }
        void CheckLegacyFrame(int id)
        {
            // The previous save format has neither a fill nor a cover field.
            var old=JsonUtility.FromJson<Crop>("{\"source\":\"full\",\"scale\":1,\"x\":0.05,\"y\":0}");
            Verify(old.fill==Crop.Legacy&&!old.cover,"v2 defaults");
            string key;
            using(var edit=new FramingSession(prints,db.cards[id],id)){
                edit.BuiltIn(true);
                edit.crop.fill=old.fill;
                edit.Position(new Vector2(old.x,old.y));edit.Mark();
                key=ImageFile.Hash(edit.Capture());
                edit.Commit();
            }
            using(var edit=new FramingSession(new Prints(db),db.cards[id],id)){
                Verify(edit.Legacy&&!edit.Dirty&&edit.Preview is Texture2D&&ImageFile.Hash(edit.Capture())==key,
                    "v2 opens its actual stored PNG");
                var at=edit.Offset;
                edit.Backdrop();
                Verify(!edit.Legacy&&edit.Dirty&&at==edit.Offset&&ImageFile.Hash(edit.Capture())!=key,
                    "opt into the new background with the same position");
                edit.Undo(-1);
                Verify(edit.Legacy&&!edit.Dirty&&ImageFile.Hash(edit.Capture())==key,"undo returns to v2");
            }
            Verify(new Prints(db).Frame(id).output==key,"opening v2 never rewrites it");
            prints.Commit(id,null,null,null);
        }

        IEnumerator FramingTest()
        {
            Verify(isAudit,"private profile");
            int id=db.Id("Q18"),missing=db.Id("BD12");
            Verify(FramingSession.CoverRatio(1600,100)==16&&FramingSession.CoverRatio(100,1700)>16,
                "do not promise coverage beyond 16x");
            var paper=ImageFile.EdgeTone(new byte[]{255,255,255,255,255,255,255,255,0,0,0,255},3,1);
            Verify(paper.x>.999f&&paper.y>.999f&&paper.z>.999f&&paper.w==0,"paper ignores sparse black text");
            Verify(id>=0&&missing>=0&&prints.Pending(missing),"fixture IDs");
            var window=Prints.ArtWindow;
            Verify(Mathf.RoundToInt(window.x*Prints.FaceW)==30&&Mathf.RoundToInt((1-window.yMax)*Prints.FaceH)==122&&
                Mathf.RoundToInt(window.width*Prints.FaceW)==600&&Mathf.RoundToInt(window.height*Prints.FaceH)==600,
                "custom and high-resolution thumbnails use the full illustration");
            OpenLibrary(false);
            OpenFraming(id);yield return Drawn;yield return Drawn;
            Verify(page==Place.Framing&&framer.SourceReady&&!framer.Dirty&&framer.originalAvailable,"open editor");
            Snap("frame");
            // Identity should keep source colours, dimensions and orientation through a linear project.
            var raw=ImageFile.Open(ImageFile.Read(prints.BuiltIn(id,false)),true);
            var encoded=ImageFile.Open(framer.Capture(),true);
            Verify(encoded.width==600&&encoded.height==600,"600 square");
            var before=raw.GetPixels32();var after=encoded.GetPixels32();
            int mismatch=0;
            for(int k=0;k<before.Length;k++){
                var a=before[k];var b=after[k];
                if(Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b)>5)mismatch++;
            }
            Destroy(raw);Destroy(encoded);
            Debug.Log("Framing identity • "+mismatch+" / "+before.Length+" above 5 RGB sum");
            Verify(mismatch<before.Length*.01f,"orientation / gamma mismatch");
            framer.BuiltIn(true);
            Verify(framer.crop.source=="full"&&framer.Dirty,"restore original");
            yield return Drawn;yield return Drawn;Snap("original");
            CheckMargins(framer,false);
            int vertical=db.Id("MM-E4");
            using(var portrait=new FramingSession(prints,db.cards[vertical],vertical)){
                portrait.BuiltIn(true);
                CheckMargins(portrait,true);
            }
            framer.Fit(true);
            float old=framer.crop.scale;
            var pivot=new Vector2(-.175f,.12f);
            framer.Zoom(old*1.1f,pivot);framer.Mark();
            Verify((framer.Offset+.1f*pivot).magnitude<.0001f,"anchor");
            framer.Shift(17,-24);
            var crop=framer.crop.Copy();
            framer.Undo(-1);Verify(framer.CanRedo&&framer.crop.y!=crop.y,"undo");
            framer.Undo(1);Verify(framer.crop.x==crop.x&&framer.crop.y==crop.y,"redo");
            yield return Drawn;yield return Drawn;Snap("framed");
            LeaveFraming();yield return Drawn;Verify(overlay==Overlay.LeaveFraming,"prevent accidental exit");ClosePopup();
            SaveFraming();yield return Drawn;
            Verify(prints.Customized(id)&&prints.Matched(id)&&page==Place.Library,"same source retains review");
            var other=new Prints(db);
            var reload=other.Frame(id);
            Verify(other.Customized(id)&&reload.IsSaved&&reload.source=="full"&&reload.cover
                &&reload.fill==Crop.Auto&&Math.Abs(reload.x-crop.x)<.0001f,"cold load");
            var digest=reload.output;
            OpenFraming(id);
            framer.Zoom(16,Vector2.zero);framer.Position(new Vector2(55,-72));
            Verify(framer.crop.x<=8&&framer.crop.y>=-8,"clamp");
            CloseFraming();
            Verify(new Prints(db).Frame(id).output==digest,"cancel retains saved state");
            OpenFraming(missing);yield return Drawn;yield return Drawn;Snap("pending");
            Verify(framer.IsWaiting,"missing blank");
            // Use an existing shipped image only as private test data. Never change a card asset.
            var testPath=Path.Combine(audit,"Đầu vào kiểm thử.webp");
            File.Copy(prints.BuiltIn(id,true),testPath,true);
            var stable=ImageFile.Hash(ImageFile.Read(testPath));
            framer.Import(testPath);
            Verify(framer.crop.source==stable&&framer.crop.IsPrivate&&framer.Dirty,"unicode path");
            CheckMargins(framer,false);
            byte[] png=framer.Capture();
            string bad=Path.Combine(audit,"bad.png");
            File.WriteAllText(bad,"not an image");
            bool refused=false;
            try{framer.Import(bad);}catch(IOException){refused=true;}catch(InvalidDataException){refused=true;}
            Verify(refused&&framer.crop.source==stable&&ImageFile.Hash(framer.Capture())==ImageFile.Hash(png),"failed import did not replace draft");
            SaveFraming();
            Verify(ImageFile.Hash(ImageFile.Read(testPath))==stable,"original preserved");
            File.Delete(testPath);
            var third=new Prints(db);
            Verify(third.IsPrivate(missing)&&!third.Pending(missing)&&third.Frame(missing).output==ImageFile.Hash(png),"import reload");
            Verify(third.Get(missing).width==660&&third.Customized(missing),"apply to face");
            Verify(third.Frame(id).output==digest,"per card separation");
            // Move only the isolated audit profile's copy, never a user file.
            var blob=ImageFile.Local(stable,true);
            string moved=blob+".audit";
            File.Move(blob,moved);
            try{
                using(var lost=new FramingSession(third,db.cards[missing],missing)){
                    Verify(lost.SourceLost&&!lost.SourceReady&&!lost.Dirty&&lost.Preview is Texture2D
                        &&ImageFile.Hash(lost.Capture())==ImageFile.Hash(png),"missing source retains PNG without a reset");
                }
            }finally{File.Move(moved,blob);}
            OpenFraming(missing);
            Verify(framer.SourceReady&&framer.crop.source==stable&&!framer.Dirty,"reopen after source moved");
            framer.Import(prints.BuiltIn(db.Id("MM-02"),true));
            Verify(framer.HasAlpha&&framer.crop.light,"dark subject on transparent input uses a light matte");
            framer.Revert();Verify(!framer.Dirty&&framer.crop.source==stable,"revert after selecting another source");
            framer.BuiltIn(false);
            Verify(framer.IsWaiting&&framer.Dirty,"pending reset preview");
            SaveFraming();
            Verify(prints.Pending(missing)&&!new Prints(db).Customized(missing),"reset import");
            OpenFraming(id);framer.BuiltIn(false);SaveFraming();
            Verify(!prints.Customized(id)&&!new Prints(db).Customized(id),"reset existing");
            CheckLegacyFrame(id);
            int alpha=db.Id("MM-02");
            OpenFraming(alpha);framer.BuiltIn(true);
            Verify(framer.HasAlpha&&framer.crop.light,"preselected light matte for transparent cat");
            var light=ImageFile.Hash(framer.Capture());
            yield return Drawn;yield return Drawn;Snap("light");
            framer.Backdrop();var dark=ImageFile.Hash(framer.Capture());
            Verify(!framer.crop.light&&dark!=light,"contrast changes background");
            framer.Undo(-1);
            Verify(framer.crop.light&&light==ImageFile.Hash(framer.Capture()),"matte undo");
            SaveFraming();OpenFraming(alpha);
            Verify(framer.HasAlpha&&framer.crop.light&&!framer.Dirty&&framer.crop.output==light,"matte persists");
            framer.BuiltIn(false);SaveFraming();
            // Imported files have no inherited verification, even if the
            // player selected the same bytes as a shipped photo.
            int local=db.Id("MM-01");
            int lesson=Array.FindIndex(practice.clips,p=>Array.IndexOf(p.shown,"MM-01")>=0);
            PickTraining(lesson);
            int beforeCopy=practiceMatches[lesson];
            Verify(prints.Matched(local)&&beforeCopy>0,"source matches before import");
            yield return Drawn;
            yield return Press("Đã khớp  ",-1,true);
            libraryRoom.CheckVerified();
            OpenFraming(local);framer.Import(prints.BuiltIn(local,true));SaveFraming();
            yield return Drawn;yield return Drawn;
            libraryRoom.CheckVerified();
            PickTraining(lesson);
            Verify(prints.PrivateArt(local)&&!prints.Matched(local)&&practiceMatches[lesson]==beforeCopy-1&&
                db.Evidence(local).Verified,"private copy excluded, original evidence retained");
            yield return Press("Đã khớp  ",-1,true);
            libraryRoom.InspectExample(local);yield return Drawn;
            yield return Press("Gốc meme");Snap("private-source");
            yield return Press("Về chi tiết lá");Back();yield return Drawn;
            OpenFraming(local);framer.BuiltIn(false);SaveFraming();yield return Drawn;
            PickTraining(lesson);
            Verify(prints.Matched(local)&&practiceMatches[lesson]==beforeCopy,"reset restores source match");
            // Keep the personalized face in the match and the unmodified
            // evidence in the reference panel, even when opened via X1.
            int first=db.Id("X1"),piece=db.Id("X2");
            Verify(prints.Get(piece)==prints.Reference(piece),"unchanged print shares one texture");
            OpenFraming(piece);framer.Import(prints.BuiltIn(piece,false));
            framer.Zoom(2f,Vector2.zero);framer.Mark();SaveFraming();
            yield return Drawn;
            Verify(prints.PrivateArt(piece)&&prints.Matched(first)&&!prints.Matched(piece),"private X2 only");
            var liveFace=prints.Get(piece);
            var bundled=prints.Reference(piece);
            Verify(liveFace!=bundled&&prints.Get(piece)==liveFace&&prints.Reference(piece)==bundled,
                "two bounded cache entries, separate reference");
            libraryRoom.InspectExample(first);yield return Drawn;
            yield return Press("Gốc meme");Snap("reference-from-x1");
            yield return Press("Mảnh X2");
            Verify(libraryRoom.HasSource(piece)&&libraryRoom.Showing(first),"reference navigation preserves the edit target");
            Snap("reference-x2");
            yield return Press("Xem sáu lá và clip X1");
            yield return WaitForOriginalPieces();Snap("private-clip-room");
            yield return Press("Về gốc meme");
            Verify(libraryRoom.HasSource(piece)&&prints.PrivateArt(piece),"return to X2 without changing it");
            yield return Press("Về chi tiết lá");Back();yield return Drawn;
            libraryRoom.InspectExample(piece);yield return Drawn;Snap("custom-x2");
            Back();yield return Drawn;
            OpenFraming(piece);framer.BuiltIn(false);SaveFraming();yield return Drawn;
            Verify(prints.Matched(piece)&&prints.Reference(piece)==prints.Get(piece),"restored single face");
            libraryRoom.InspectExample(piece);yield return Drawn;Snap("restored-x2");
            Back();yield return Drawn;
            Home();yield return Drawn;yield return Drawn;
            Debug.Log("Framing PASS • drag, zoom anchor, undo, reload, reset, private WebP, invalid image, pending, preservation, flat tones, edge lock, missing source, v2");
        }
    }
}
