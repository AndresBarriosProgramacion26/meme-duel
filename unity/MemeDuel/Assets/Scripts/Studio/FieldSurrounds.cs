using UnityEngine;
using static MemeDuel.StudioModel;
using static MemeDuel.Swatch;

namespace MemeDuel
{
    internal sealed partial class DuelStage
    {
        // Shared meshes and materials. Set these blocks only when dressing a
        // field, never per slot per frame. Hull vertices straddle both seats.
        Renderer[] frame;
        public const int FieldCount=4;
        // These ids are also used in saved profiles, replays and the LAN handshake.
        static readonly string[] names={"Toàn cầu","Phố đèn lồng","Vịnh san hô","Trạm quỹ đạo"};
        public static string FieldName(int style)=>names[style];
        public static Color Accent(int style,int seat)=>style switch {
            1=>C(seat==0?0xffbd37:0xff793a),2=>C(0x43f6e8),3=>C(0xdbabff),
            _=>Team(seat)
        };

        readonly MaterialPropertyBlock finishes=new MaterialPropertyBlock();

        static Color Finish(Renderer piece,int seat,int style)
        {
            if(style==0)return piece.name switch {
                "Night"=>C(0x080f29),"Rim"=>C(0x305599),"Coal"=>C(0x10173a),
                "Steel"=>C(0x284875),"Ice"=>C(0x89c5ea),"Cobalt"=>C(0x4141ef),
                "Beam" or "Home" or "Away"=>Team(seat),_=>piece.sharedMaterial.color
            };
            if(style==2)return piece.name switch {
                "Night"=>C(0x031d2c),"Rim"=>C(0x258892),"Coal"=>C(0x063944),
                "Cobalt"=>C(0x16807d),"Ice"=>C(0xffdc86),"Steel"=>C(0x35ac9a),
                "Acid"=>C(0xff9365),"Beam"=>C(0x56ffe9),"Home" or "Away"=>Team(seat),
                _=>piece.sharedMaterial.color
            };
            if(style==3)return piece.name switch {
                "Night"=>C(0x15102f),"Rim"=>C(0x684ab1),"Coal"=>C(0x302756),
                "Cobalt"=>C(0x54339c),"Ice"=>C(0xffbb8a),"Steel"=>C(0x927aca),
                "Acid" or "Beam"=>C(0xa9eaff),"Home" or "Away"=>Team(seat),
                _=>piece.sharedMaterial.color
            };
            return piece.name switch {
                "Night"=>C(0x311423),"Rim"=>C(0xaa3524),"Coal"=>C(0x481221),
                "Cobalt"=>C(0xa31e2d),"Ice"=>C(0xf1bc69),"Steel"=>C(0x925031),
                "Acid" or "Beam"=>C(0xffdb73),"Home" or "Away"=>C(0xff7a31),
                _=>piece.sharedMaterial.color
            };
        }
        void Decorate(int near,int far)
        {
            foreach(var piece in frame){
                finishes.Clear();
                finishes.SetFloat("_Dual",1);
                finishes.SetColor("_Color",Finish(piece,0,near));
                finishes.SetColor("_FarColor",Finish(piece,1,far));
                piece.SetPropertyBlock(finishes);
            }
            for(int seat=0;seat<2;seat++){
                int style=seat==0?near:far;
                if(IsDuel){
                    platforms[seat].Dress(style,Team(seat),seat==0?1:-1);
                    DressScenery(seat,style);
                }
            }
        }

        public void ShowFieldPreview()
        {
            ClearPreview();
            CancelScene();
            for(int seat=0;seat<2;seat++)DisplayWear(seat,8000);
            foreach(var cell in slots){
                if(cell.zone==Zone.Unit&&cell.index>=5)cell.side=0;
                cell.id=-2;cell.occupied=cell.guard=cell.shown=cell.concealed=false;
                cell.face.enabled=cell.shadow.enabled=false;
                foreach(var layer in cell.stack)layer.enabled=false;
                Light(cell,false,false);
            }
        }
    }
}
