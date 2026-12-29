using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Courier
{
    // Mesh and texture ownership lives alongside their scene, including on restart.
    sealed class LandscapeAssets : MonoBehaviour
    {
        readonly List<Object> assets=new();

        public T Own<T>(T obj) where T : Object
        {
            obj.hideFlags=HideFlags.DontSave;
            assets.Add(obj);
            return obj;
        }

        public Material Matte(string label,Texture texture,Vector4 finish)
        {
            var mat=Own(new Material(Resources.Load<Shader>("ClaySurface")) {name=label});
            mat.SetTexture("_BaseMap",texture);
            mat.SetVector("_Finish",finish);
            return mat;
        }

        public GameObject Render(string label,Mesh mesh,Material material,bool cast=true,Mesh collision=null)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(transform,false);
            // Install the collider first. In players AddComponent<MeshCollider>
            // otherwise tries to cook the visual mesh from the MeshFilter.
            if(collision) obj.AddComponent<MeshCollider>().sharedMesh=collision;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=cast?ShadowCastingMode.On:ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return obj;
        }

        void OnDestroy()
        {
            foreach(var asset in assets) CoreUtils.Destroy(asset);
        }
    }
}
