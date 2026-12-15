using UnityEngine;

namespace MemeDuel
{
    /// <summary>
    /// The familiar gallery positions the outfit and advances its pose from 0 to 1.
    /// Setup is safe to call again to change the accent color.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed partial class Headliner : MonoBehaviour
    {
        public void Setup(Color tint) => Setup(tint,0);

        /// <summary>Use the same model index as DuelFamiliar. Unknown indices default to Mướp.</summary>
        public void Setup(Color tint, int familiar)
        {
            Prepare(tint,familiar);
            Animate(0f);
        }

        public void Animate(float progress) => Pose(Mathf.Clamp01(progress));

        void OnDestroy() => Release();

        partial void Prepare(Color tint, int familiar);
        partial void Pose(float progress);
        partial void Release();
    }
}
