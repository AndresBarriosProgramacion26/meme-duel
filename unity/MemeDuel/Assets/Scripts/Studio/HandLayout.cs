using UnityEngine;

namespace MemeDuel
{
    // A card must meet the same centre and tangent in the HUD, the deal, flight and replay.
    // Positions in this file are UI points. Enemy draws and hand costs never map to a card ID.
    internal static class HandLayout
    {
        public static float Spacing(int side,int count)=>side==0?
            Mathf.Min(107,736f/Mathf.Max(1,count-1)):Mathf.Min(57,538f/Mathf.Max(1,count));
        public static float Width(int side)=>side==0?112:66;
        public static float Height(int side)=>Width(side)*Prints.FaceH/Prints.FaceW;
        public static float Top(bool replay)=>replay?791:765;
        public static float Lift(bool reduced)=>reduced?8:44;
        public static Vector2 Center(int side,int count,int index,bool replay)
        {
            float f=index-(count-1)*.5f;
            float h=side==0?Top(replay)+Height(0)/2+Mathf.Abs(f)*Mathf.Min(6,37f/Mathf.Max(1,count)):
                14-Mathf.Abs(f)*1.5f;
            return new Vector2(800+Spacing(side,count)*f,h);
        }
        public static float Angle(int side,int count,int index)
        {
            float f=index-(count-1)*.5f;
            return side==0?Mathf.Clamp(f*2.3f,-12,12):180-Mathf.Clamp(f*3,-23,23);
        }
        public static Rect Bounds(int side,int count,int index,bool replay,bool raised=false,bool reduced=false)
        {
            var v=Center(side,count,index,replay);
            var w=Width(side);var h=Height(side);
            return new Rect(v.x-w/2,v.y-h/2-(raised?Lift(reduced):0),w,h);
        }
    }
}
