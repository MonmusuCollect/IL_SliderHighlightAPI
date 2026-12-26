using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SliderHighlightAPI
{
    /// <summary>One highlight copy of one source renderer, created on first use.</summary>
    internal sealed class Overlay
    {
        private readonly string _sourceName;
        private readonly string _name;
        private OverlayBehaviour _behaviour;
        private Mesh _sourceMesh;
        private Mesh _mesh;
        private bool _wanted;
        private BoneWeight[] _weights;

        public Overlay(string sourceName, int id)
        {
            _sourceName = sourceName;
            _name = "HighlightApi_" + sourceName + "_" + id;
        }

        public bool IsStale
        {
            get
            {
                return _behaviour == null || _behaviour.Source == null
                    || _behaviour.Source.sharedMesh != _sourceMesh
                    || _behaviour.Source.rootBone != _behaviour.Target.rootBone;
            }
        }

        public void ApplyVisibility()
        {
            if (_behaviour != null) _behaviour.Target.enabled = _wanted && !HighlightApi.Hidden;
        }

        public void Show(ChaControl cha, bool visible, HashSet<string> selected, Color tint)
        {
            if (!visible)
            {
                _wanted = false;
                ApplyVisibility();
                return;
            }

            // Rebuild if the overlay is gone or the character's mesh was swapped
            if (IsStale) Build(cha);
            if (_behaviour == null) return;

            var target = _behaviour.Target;
            var bones = _behaviour.Source.bones;
            target.bones = bones;

            var mask = new bool[bones.Length];
            var any = false;
            for (var i = 0; i < bones.Length; i++)
                any |= mask[i] = bones[i] != null && selected.Contains(bones[i].name);

            _wanted = any;
            ApplyVisibility();
            if (!any) return;

            var colors = new Color32[_weights.Length];
            Color32 black = UnityEngine.Color.black;
            Color32 full = tint;
            for (var i = 0; i < colors.Length; i++)
            {
                var w = _weights[i];
                var sum = 0f;
                if (mask[w.boneIndex0]) sum += w.weight0;
                if (mask[w.boneIndex1]) sum += w.weight1;
                if (mask[w.boneIndex2]) sum += w.weight2;
                if (mask[w.boneIndex3]) sum += w.weight3;
                colors[i] = Color32.Lerp(black, full, sum);
            }
            target.sharedMesh.colors32 = colors;
        }

        private void Build(ChaControl cha)
        {
            Destroy();
            var source = cha.objRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .FirstOrDefault(x => x.name == _sourceName);
            if (source == null || source.sharedMesh == null) return;

            var go = new GameObject(_name);
            go.layer = source.gameObject.layer;
            go.transform.SetParent(source.transform, false);

            var target = go.AddComponent<SkinnedMeshRenderer>();
            target.rootBone = source.rootBone;
            target.bones = source.bones;
            target.localBounds = source.localBounds;
            target.sharedMesh = Object.Instantiate(source.sharedMesh);

            // Every submesh needs the highlight material
            target.sharedMaterials = Enumerable.Repeat(SliderHighlightApiPlugin.Material, source.sharedMesh.subMeshCount).ToArray();

            _behaviour = go.AddComponent<OverlayBehaviour>();
            _behaviour.Source = source;
            _behaviour.Target = target;
            _sourceMesh = source.sharedMesh;
            _mesh = target.sharedMesh;
            _weights = _sourceMesh.boneWeights;
        }

        public void Destroy()
        {
            if (_behaviour != null)
            {
                Object.Destroy(_behaviour.gameObject);
            }
            // The mesh outlives its GameObject, so destroy it separately
            if (_mesh != null) Object.Destroy(_mesh);
            _behaviour = null;
            _mesh = null;
        }
    }

    internal sealed class OverlayBehaviour : MonoBehaviour
    {
        public SkinnedMeshRenderer Source;
        public SkinnedMeshRenderer Target;

        // Keep expressions in step with the source renderer
        private void LateUpdate()
        {
            if (Source == null || !Target.enabled || Source.sharedMesh == null) return;
            var count = Mathf.Min(Source.sharedMesh.blendShapeCount, Target.sharedMesh.blendShapeCount);
            for (var i = 0; i < count; i++)
                Target.SetBlendShapeWeight(i, Source.GetBlendShapeWeight(i));
        }

        // Covers the character being destroyed
        private void OnDestroy()
        {
            if (Target != null && Target.sharedMesh != null) Destroy(Target.sharedMesh);
        }
    }
}
