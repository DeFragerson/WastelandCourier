using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // Bind after the spare crates have spawned. One material per original asset
    // keeps all instances shared, including both crate LODs. Only this scene is touched.
    [DisallowMultipleComponent]
    public sealed class SurfaceFinish : MonoBehaviour
    {
        readonly Dictionary<Material,Material> finishes = new();
        readonly Dictionary<MeshRenderer,Material[]> originals = new();

        void OnEnable()
        {
            var shader = Resources.Load<Shader>("ClaySurface");
            if (!shader || !shader.isSupported || originals.Count != 0) return;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled) continue;
                var source = renderer.sharedMaterials;
                Material[] slots = null;
                for (int i = 0; i < source.Length; i++)
                {
                    var old = source[i];
                    if (!old || old.shader.name != "Universal Render Pipeline/Lit" ||
                        old.GetFloat("_Surface") > 0 || old.IsKeywordEnabled("_EMISSION") ||
                        old.IsKeywordEnabled("_ALPHATEST_ON") || old.name == "Glass") continue;
                    if (!finishes.TryGetValue(old,out var matte))
                    {
                        matte = new Material(shader) {name = old.name+" (Clay)", hideFlags = HideFlags.DontSave};
                        matte.SetTexture("_BaseMap",old.GetTexture("_BaseMap"));
                        matte.SetTextureScale("_BaseMap",old.GetTextureScale("_BaseMap"));
                        matte.SetTextureOffset("_BaseMap",old.GetTextureOffset("_BaseMap"));
                        matte.SetColor("_BaseColor",old.GetColor("_BaseColor"));
                        matte.SetVector("_Finish",Finish(old.name));
                        // The generated lamp switches activate the faces themselves. Preserve
                        // their glow even if Unity stripped the Lit emission keyword.
                        if(old.name is "Reverse" or "Stop" or "Indicator") matte.SetFloat("_Bulb",1);
                        finishes.Add(old,matte);
                    }
                    slots ??= (Material[])source.Clone();
                    slots[i] = matte;
                }
                if (slots == null) continue;
                originals.Add(renderer,source);
                renderer.sharedMaterials = slots;
            }
        }

        // Model-space cells per unit, pigment contrast, broad sheen, grazing fill.
        static Vector4 Finish(string material) => material switch
        {
            "Shale" or "Siltstone" or "Granite" or "Rust rock" or "Escarpment"
                => new Vector4(14f,.080f,.014f,.019f),
            "Juniper" or "Pine" or "Sage" or "Birch" or "Alder" or "Sumac" or "Amber leaf" or "Tawny" or "Bark" or "Reed"
                => new Vector4(9f,.067f,.011f,.017f),
            "Hardpan" or "Gravel" or "Dust" or "Packed earth" or "Wheel paths" or "Ruts"
                => new Vector4(6f,.088f,.009f,.006f),
            "Signal" or "Limestone" or "Brake" or "Stencil" or "Amber" or "Ruby"
                => new Vector4(18f,.038f,.031f,.030f),
            "Timber" or "Ash" or "Oak" => new Vector4(13f,.084f,.033f,.039f),
            "Rubber" or "Graphite" => new Vector4(23f,.072f,.020f,.029f),
            "Steel" or "Galvanized" => new Vector4(19f,.067f,.056f,.049f),
            _ => new Vector4(18f,.083f,.052f,.052f)
        };

        void OnDisable()
        {
            foreach (var pair in originals) if (pair.Key) pair.Key.sharedMaterials = pair.Value;
            originals.Clear();
            foreach (var m in finishes.Values) CoreUtils.Destroy(m);
            finishes.Clear();
        }
    }
}
