using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SliderHighlightAPI
{
    public sealed class HighlightHandle : IDisposable
    {
        private readonly ChaControl _cha;
        private readonly Overlay _body;
        private readonly Overlay _face;
        private readonly HashSet<string> _bones = new HashSet<string>();
        private readonly AccessoryOverlay _accessory;
        private int _slot = -1;
        private Color? _color;
        private float _intensity = 1f;
        private bool _disposed;

        internal HighlightHandle(ChaControl cha, Color? color, int id)
        {
            _cha = cha;
            _color = color;
            _body = new Overlay("o_body_a", id);
            _face = new Overlay("cf_O_face", id);
            _accessory = new AccessoryOverlay(id);
        }

        /// <summary>False once disposed or once the character is destroyed.</summary>
        public bool IsValid
        {
            get { return !_disposed && _cha != null; }
        }

        /// <summary>Set to null to follow the user's default color.</summary>
        public Color? Color
        {
            get { return _color; }
            set { _color = value; Refresh(); }
        }

        /// <summary>0 to 1. Lower values give a fainter highlight.</summary>
        public float Intensity
        {
            get { return _intensity; }
            set { _intensity = Mathf.Clamp01(value); Refresh(); }
        }

        /// <summary>Highlight the skin weighted to these bones, replacing the previous selection.</summary>
        public void SetBones(IEnumerable<Transform> bones, bool includeChildren = false)
        {
            if (!IsValid) return;
            _bones.Clear();
            _slot = -1;
            if (bones != null)
            {
                foreach (var bone in bones)
                {
                    // Ignore bones that belong to another object
                    if (bone == null || !bone.IsChildOf(_cha.objRoot.transform)) continue;
                    if (includeChildren)
                        foreach (var child in bone.GetComponentsInChildren<Transform>(true)) _bones.Add(child.name);
                    else
                        _bones.Add(bone.name);
                }
            }
            Refresh();
        }

        /// <summary>Same as the Transform overload, looking bones up by name. Children are not included.</summary>
        public void SetBones(params string[] boneNames)
        {
            if (!IsValid) return;
            var wanted = new HashSet<string>(boneNames ?? new string[0]);
            var found = _cha.objRoot.GetComponentsInChildren<Transform>(true).Where(x => wanted.Contains(x.name)).ToList();
            foreach (var missing in wanted.Where(n => found.All(t => t.name != n)))
                SliderHighlightApiPlugin.Log.LogDebug("Bone not found: " + missing);
            SetBones(found);
        }

        /// <summary>Highlight the accessory in a slot (0 is the first), replacing the previous selection.</summary>
        public void SetAccessory(int slot)
        {
            if (!IsValid) return;
            _bones.Clear();
            _slot = slot < 0 ? -1 : slot;
            Refresh();
        }

        private bool Visible
        {
            get { return SliderHighlightApiPlugin.Enabled.Value && (_bones.Count > 0 || _slot >= 0); }
        }

        internal bool IsStale
        {
            get { return IsValid && Visible && (_slot >= 0 ? _accessory.IsStale(_cha) : _body.IsStale || _face.IsStale); }
        }

        internal void ApplyVisibility()
        {
            _body.ApplyVisibility();
            _face.ApplyVisibility();
            _accessory.ApplyVisibility();
        }

        public void Clear()
        {
            if (!IsValid) return;
            _bones.Clear();
            _slot = -1;
            Refresh();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _body.Destroy();
            _face.Destroy();
            _accessory.Destroy();
            HighlightApi.Remove(this);
        }

        internal void Refresh()
        {
            if (!IsValid) return;
            var visible = Visible;
            var tint = (_color ?? SliderHighlightApiPlugin.DefaultColor.Value) * _intensity;
            var skin = visible && _slot < 0;
            _body.Show(_cha, skin, _bones, tint);
            _face.Show(_cha, skin, _bones, tint);
            _accessory.Show(_cha, _slot, visible && _slot >= 0, tint);
        }
    }
}
