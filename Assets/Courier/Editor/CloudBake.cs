using System.IO;
using UnityEditor;
using UnityEngine;

// Tileable alpha shared by the world sky and the aerial screen.
public static class CloudBake
{
    const int Size=512;
    const string Path="Assets/Courier/Resources/CloudVeil.png";
    static float Smooth(float v) => v*v*(3-2*v);

    static float Octave(float u,float v,int size)
    {
        float x=u*size+19.54f, y=v*size+37.47f;
        float a=Mathf.Lerp(Mathf.PerlinNoise(x,y),Mathf.PerlinNoise(x-size,y),Smooth(u));
        float b=Mathf.Lerp(Mathf.PerlinNoise(x,y-size),Mathf.PerlinNoise(x-size,y-size),Smooth(u));
        return Mathf.Lerp(a,b,Smooth(v));
    }

    [MenuItem("Courier/Bake cloud layer")]
    public static void Bake()
    {
        var mask=new Texture2D(Size,Size,TextureFormat.RGBA32,false);
        try
        {
            var pixels=new Color32[Size*Size];
            for(int i=0;i<pixels.Length;i++)
            {
                float u=(i%Size+.5f)/Size, v=(i/Size+.5f)/Size;
                float n=0,w=1,weight=0;
                for(int size=4;size<=128;size*=2)
                {
                    n+=w*Octave(u,v,size);
                    weight+=w;
                    w*=.56f;
                }
                float coverage=Smooth(Mathf.InverseLerp(.435f,.656f,n/weight));
                pixels[i]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255*coverage));
            }
            mask.SetPixels32(pixels);
            mask.Apply(false);
            File.WriteAllBytes(Path,mask.EncodeToPNG());
            AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
            importer.wrapMode=TextureWrapMode.Repeat;
            importer.filterMode=FilterMode.Trilinear;
            importer.mipmapEnabled=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Debug.Log("CLOUD baked "+Path);
        }
        finally { Object.DestroyImmediate(mask); }
    }
}
