using UnityEngine;

namespace MemeDuel
{
    // Use the same anchors for the deal, hand, hit tests, flight and replay.
    // The support row ends around y=749. Leave room for the rotated corners,
    // trim and shadow on a 1600 x 900 canvas, even when the hand is full.
    internal static class HandLayout
    {
        public static float Spacing(int side,int count)=>side==0?
            Mathf.Min(90,758f/Mathf.Max(1,count-1)):Mathf.Min(46,526f/Mathf.Max(1,count));
        public static float Width(int side)=>side==0?79:38;
        public static float Height(int side)=>Width(side)*Prints.FaceH/Prints.FaceW;
        public static float Top(bool replay)=>757;
        public static float Lift(bool reduced)=>reduced?3:40;
        public static Vector2 Center(int side,int count,int index,bool replay)
        {
            float f=index-(count-1)*.5f;
            float edge=Mathf.Abs(f)*2/Mathf.Max(1,count-1);
            float y=side==0?Top(replay)+Height(0)*.5f+edge*edge*2:40-edge*edge;
            return new Vector2(800+Spacing(side,count)*f,y);
        }
        public static float Angle(int side,int count,int index)
        {
            float f=index-(count-1)*.5f;
            return side==0?Mathf.Clamp(f*1.25f,-4,4):180-Mathf.Clamp(f*1.7f,-5,5);
        }
        public static Rect Bounds(int side,int count,int index,bool replay,bool raised=false,bool reduced=false)
        {
            var v=Center(side,count,index,replay);
            float w=raised&&side==0&&!reduced?102:Width(side);
            float h=w*Prints.FaceH/Prints.FaceW;
            return new Rect(v.x-w*.5f,v.y-Height(side)*.5f-(raised?Lift(reduced):0),w,h);
        }
    }
}
