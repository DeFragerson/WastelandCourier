using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class BakeAssets
{
    // Replace generated contents in place so existing scene and prefab references survive.
    public static T Save<T>(T source, string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset)
        {
            AssetDatabase.CreateAsset(source,path);
            return source;
        }
        EditorUtility.CopySerialized(source,asset);
        EditorUtility.SetDirty(asset);
        Object.DestroyImmediate(source);
        return asset;
    }

    public static Material Lit(string name) => new(Shader.Find("Universal Render Pipeline/Lit")) { name=name };

    // Depot and verge only edit selected properties of their existing materials.
    public static Material OpenLit(string folder, string name)
    {
        string path = folder+name+".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        mat = Lit(name);
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }

    public static Material Paint(string folder, string name, string hex, float smoothness, float emission=0)
    {
        var mat = Lit(name);
        ColorUtility.TryParseHtmlString("#"+hex,out Color color);
        mat.SetColor("_BaseColor",color);
        mat.SetFloat("_Smoothness",smoothness);
        if (emission > 0)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",color*emission);
        }
        return Save(mat,folder+name+".mat");
    }

    public static Mesh SaveMesh(string folder, string name, List<Vector3> points, IReadOnlyList<List<int>> faces)
    {
        var mesh = new Mesh { name=name };
        mesh.SetVertices(points);
        mesh.subMeshCount = faces.Count;
        for (int i=0; i<faces.Count; i++) mesh.SetTriangles(faces[i],i);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return Save(mesh,folder+name+".asset");
    }

    public static MeshRenderer Draw(GameObject target, Mesh mesh, params Material[] materials)
    {
        target.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = target.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        return renderer;
    }

    public static TextureImporter ImportPng(string path, byte[] png, TextureWrapMode wrap)
    {
        File.WriteAllBytes(path,png);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = wrap;
        importer.filterMode = FilterMode.Trilinear;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        return importer;
    }
}
