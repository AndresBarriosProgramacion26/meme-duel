using UnityEngine;

namespace MemeDuel
{
    /// <summary>A screen-independent animated mascot. Its root transform belongs to the arena.</summary>
    // Editor thumbnails instantiate the rig transiently. Receive OnDestroy there too.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed partial class DuelFamiliar : MonoBehaviour
    {
        // Stable on disk and over LAN. The original four are the story cast.
        public const int Originals=4, Count=8;
        public static readonly string[] Names={"Mướp","Bit","Yuzu","Quạc","Turbo","Lân","Mực","Luna"};
        public static bool Valid(int model)=>(uint)model<Count;
        public static int Safe(int model)=>Valid(model)?model:0;
        public int Model=>modelIndex;
        int modelIndex = -1;
        bool reducedMotion;
        float lookElevation = 22f;

        public void Setup(int model)
        {
            int index = Safe(model);
            if (modelIndex == index) return;
            ReleaseRig();
            modelIndex = index;
            BuildRig(index);
        }

        public void React(string cue)
        {
            if (modelIndex >= 0 && !string.IsNullOrEmpty(cue)) BeginCue(cue);
        }

        public void SetReducedMotion(bool enabled)
        {
            if (reducedMotion == enabled) return;
            reducedMotion = enabled;
            if (modelIndex >= 0) Pose();
        }

        /// <summary>Supply camera elevation above the table in degrees (e.g. 60).</summary>
        public void SetLookElevation(float degrees)
        {
            float elevation = Mathf.Clamp(degrees, 0f, 80f);
            if (Mathf.Approximately(lookElevation, elevation)) return;
            lookElevation = elevation;
            if (modelIndex >= 0) Pose();
        }

        void OnDestroy() => ReleaseRig();

        partial void ReleaseRig();
        partial void BuildRig(int model);
        partial void BeginCue(string cue);
    }
}
