using System.Collections.Generic;
using KKAPI.Maker;
using UnityEngine;

namespace SliderHighlightAPI
{
    /// <summary>Highlight copies of every renderer in one accessory slot.</summary>
    internal sealed class AccessoryOverlay
    {
        private readonly string _name;
        private readonly List<AccessoryPart> _parts = new List<AccessoryPart>();
        private GameObject _accessory;
        private int _slot = -1;
        private bool _wanted;

        public AccessoryOverlay(int id)
        {
            _name = "HighlightApi_acc_" + id;
        }

        // True when the slot's item or one of its meshes has changed
        public bool IsStale(ChaControl cha)
        {
            if (AccessoriesApi.GetAccessoryObject(cha, _slot) != _accessory) return true;
            foreach (var part in _parts)
                if (part == null || part.Source == null || MeshOf(part.Source) != part.SourceMesh) return true;
            return false;
        }

        public void Show(ChaControl cha, int slot, bool visible, Color tint)
        {
            _wanted = visible;
            if (visible)
            {
                var changed = slot != _slot;
                _slot = slot;
                if (changed || IsStale(cha)) Build(cha);
                foreach (var part in _parts)
                    if (part != null)
                        foreach (var material in part.Materials) material.SetColor("_Color", tint);
            }
            ApplyVisibility();
        }

        public void ApplyVisibility()
        {
            foreach (var part in _parts)
            {
                if (part == null) continue;
                part.Wanted = _wanted;
                part.Apply();
            }
        }

        private void Build(ChaControl cha)
        {
            Destroy();
            _accessory = AccessoriesApi.GetAccessoryObject(cha, _slot);
            if (_accessory == null) return;

            foreach (var source in _accessory.GetComponentsInChildren<Renderer>(true))
            {
                // Skip overlays made by this plugin or SliderHighlight
                if (source.name.StartsWith("Highlight")) continue;
                var mesh = MeshOf(source);
                if (mesh == null) continue;

                var go = new GameObject(_name);
                go.layer = source.gameObject.layer;
                go.transform.SetParent(source.transform, false);

                Renderer target;
                var skinned = source as SkinnedMeshRenderer;
                if (skinned != null)
                {
                    var copy = go.AddComponent<SkinnedMeshRenderer>();
                    copy.rootBone = skinned.rootBone;
                    copy.bones = skinned.bones;
                    copy.localBounds = skinned.localBounds;
                    copy.sharedMesh = mesh;
                    target = copy;
                }
                else
                {
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    target = go.AddComponent<MeshRenderer>();
                }

                // One material per submesh, each with that submesh's cutout textures
                var originals = source.sharedMaterials;
                var materials = new Material[mesh.subMeshCount];
                for (var i = 0; i < materials.Length; i++)
                {
                    var material = new Material(SliderHighlightApiPlugin.Material);
                    material.SetInt("_UseMaterialColor", 1);
                    var original = originals.Length > 0 ? originals[Mathf.Min(i, originals.Length - 1)] : null;
                    CopyTexture(original, material, "_MainTex");
                    CopyTexture(original, material, "_AlphaMask");
                    materials[i] = material;
                }
                target.sharedMaterials = materials;

                var part = go.AddComponent<AccessoryPart>();
                part.Source = source;
                part.SourceMesh = mesh;
                part.Target = target;
                part.Materials = materials;
                _parts.Add(part);
            }
        }

        private static void CopyTexture(Material from, Material to, string property)
        {
            if (from != null && from.HasProperty(property)) to.SetTexture(property, from.GetTexture(property));
        }

        private static Mesh MeshOf(Renderer renderer)
        {
            var skinned = renderer as SkinnedMeshRenderer;
            if (skinned != null) return skinned.sharedMesh;
            if (!(renderer is MeshRenderer)) return null;
            var filter = renderer.GetComponent<MeshFilter>();
            return filter == null ? null : filter.sharedMesh;
        }

        public void Destroy()
        {
            foreach (var part in _parts)
            {
                if (part == null) continue;
                part.DestroyMaterials();
                Object.Destroy(part.gameObject);
            }
            _parts.Clear();
            _accessory = null;
        }
    }

    internal sealed class AccessoryPart : MonoBehaviour
    {
        public Renderer Source;
        public Mesh SourceMesh;
        public Renderer Target;
        public Material[] Materials;
        public bool Wanted;

        public void Apply()
        {
            Target.enabled = Wanted && !HighlightApi.Hidden && Source != null && Source.enabled;
        }

        private void LateUpdate()
        {
            Apply();
            var from = Source as SkinnedMeshRenderer;
            var to = Target as SkinnedMeshRenderer;
            if (!Target.enabled || from == null || to == null || SourceMesh == null) return;
            for (var i = 0; i < SourceMesh.blendShapeCount; i++)
                to.SetBlendShapeWeight(i, from.GetBlendShapeWeight(i));
        }

        public void DestroyMaterials()
        {
            if (Materials == null) return;
            foreach (var material in Materials)
                if (material != null) Destroy(material);
            Materials = new Material[0];
        }

        private void OnDestroy()
        {
            DestroyMaterials();
        }
    }
}
