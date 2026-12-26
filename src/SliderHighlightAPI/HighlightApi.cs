using System.Collections.Generic;
using UnityEngine;

namespace SliderHighlightAPI
{
    /// <summary>Entry point for other plugins. Call from the Unity main thread.</summary>
    public static class HighlightApi
    {
        private static readonly List<HighlightHandle> Handles = new List<HighlightHandle>();
        private static int _nextId;
        private static int _hideDepth;

        internal static bool Hidden
        {
            get { return _hideDepth > 0; }
        }

        // Captures can nest, so count them
        internal static void Hide()
        {
            _hideDepth++;
            ApplyVisibility();
        }

        internal static void Unhide()
        {
            if (_hideDepth > 0) _hideDepth--;
            ApplyVisibility();
        }

        private static void ApplyVisibility()
        {
            foreach (var handle in Handles) handle.ApplyVisibility();
        }

        // Drop dead handles and repaint any whose character was reloaded
        internal static void Tick()
        {
            Prune();
            foreach (var handle in Handles)
                if (handle.IsStale) handle.Refresh();
        }

        internal static void DisposeAll()
        {
            for (var i = Handles.Count - 1; i >= 0; i--) Handles[i].Dispose();
        }

        /// <summary>
        /// Create a highlight owned by the caller. Dispose it when finished.
        /// Returns null if the character is null or destroyed.
        /// </summary>
        public static HighlightHandle Create(ChaControl cha, Color? color = null)
        {
            Prune();
            if (cha == null) return null;
            SliderHighlightApiPlugin.LoadShader();
            var handle = new HighlightHandle(cha, color, ++_nextId);
            Handles.Add(handle);
            return handle;
        }

        internal static void Remove(HighlightHandle handle)
        {
            Handles.Remove(handle);
        }

        internal static void RefreshAll()
        {
            Prune();
            foreach (var handle in Handles) handle.Refresh();
        }

        // Clean up handles whose character no longer exists
        private static void Prune()
        {
            for (var i = Handles.Count - 1; i >= 0; i--)
                if (!Handles[i].IsValid) Handles[i].Dispose();
        }
    }
}
