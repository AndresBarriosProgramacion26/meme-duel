using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MemeDuel
{
    /// <summary>Draws the original square Art JPEG with a small, reversible 2D motion.</summary>
    internal sealed class SpotlightArt : IDisposable
    {
        static readonly int ClipMask = Shader.PropertyToID("_ClipMask");
        static readonly int Motion = Shader.PropertyToID("_Motion");
        readonly Texture2D source;
        Texture2D matte;
        Material material;

        public static bool Supports(string code) => SpotlightMask.Find(code) != null;

        public SpotlightArt(string code, Texture2D source)
        {
            var profile = SpotlightMask.Find(code);
            if (profile == null) throw new ArgumentException("No spotlight for this card.", nameof(code));
            if (!source) throw new ArgumentNullException(nameof(source));
            this.source = source;
            var shader = Resources.Load<Shader>("Illustrations/SpotlightArt");
            if (!shader || !shader.isSupported) return;
            matte = profile.Create();
            material = new Material(shader) {
                name = code + " · Spotlight", hideFlags = HideFlags.HideAndDontSave
            };
            if (profile.Keyword != null) material.EnableKeyword(profile.Keyword);
            if (matte) material.SetTexture(ClipMask, matte);
        }

        public void Draw(Rect bounds, float progress, float opacity)
        {
            if (!source || bounds.width <= 0f || bounds.height <= 0f || opacity <= 0f ||
                Event.current == null || Event.current.type != EventType.Repaint) return;
            if (!material)
            {
                // A device without shader support can still show the untouched square print.
                if (disposed) return;
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(opacity));
                GUI.DrawTexture(bounds, source, ScaleMode.ScaleToFit);
                GUI.color = old;
                return;
            }
            material.SetVector(Motion, new Vector4(Mathf.Clamp01(progress), Mathf.Clamp01(opacity), 0f, 0f));
            Graphics.DrawTexture(bounds, source, material);
        }

        bool disposed;
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Release(material);
            Release(matte);
            material = null;
            matte = null;
        }

        static void Release(Object value)
        {
            if (!value) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
    }
}
