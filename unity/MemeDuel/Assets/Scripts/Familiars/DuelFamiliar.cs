using UnityEngine;

namespace MemeDuel
{
    /// <summary>A screen-independent animated mascot. Its root transform belongs to the arena.</summary>
    // Editor thumbnails instantiate the rig transiently. Receive OnDestroy there too.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed partial class DuelFamiliar : MonoBehaviour
    {
        int modelIndex = -1;
        bool reducedMotion;
        float lookElevation = 22f;

        public void Setup(int model)
        {
            int index = Mathf.Clamp(model, 0, 3);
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
