using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Capture the saved course in an isolated preview. Only the ground and painted
// road markings take part, so no gameplay camera, vehicles, props or shadows of
// props can end up in the atlas. The player only needs the assembled photograph.
public static class RouteCapture
{
    const string Path = "Assets/Courier/Resources/TestWorldAtlas.png";
    const int Cols=4, Rows=2, Density=14, Border=8;
    const int W=54*Density, H=50*Density;

    // The track bake combines road paint and posts. Keep the flat paint only.
    static Mesh Decals(Mesh source)
    {
        var points=source.vertices;
        var decals=Object.Instantiate(source);
        for(int part=0;part<source.subMeshCount;part++)
        {
            int[] indices=source.GetTriangles(part);
            var keep=new List<int>();
            for(int i=0;i<indices.Length;i+=3)
            {
                var a=points[indices[i]];
                var b=points[indices[i+1]];
                var c=points[indices[i+2]];
                if(a.y>.01f && a.y<.04f && Mathf.Approximately(a.y,b.y) && Mathf.Approximately(a.y,c.y))
                    keep.AddRange(new[]{indices[i],indices[i+1],indices[i+2]});
            }
            decals.SetTriangles(keep,part);
        }
        return decals;
    }

    [MenuItem("Courier/Capture test world map")]
    public static void Bake()
    {
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
            throw new InvalidOperationException("The aerial camera needs a graphics device. Omit -nographics.");
        var preview=EditorSceneManager.OpenPreviewScene("Assets/Scenes/HaulTest.unity");
        var previous=RenderTexture.active;
        RenderTexture tile=null;
        Texture2D sheet=null;
        Mesh paint=null;
        try
        {
            Camera eye=null;
            Light sun=null;
            foreach(var root in preview.GetRootGameObjects())
            {
                if(root.name=="Proving ground")
                {
                    var batch=root.transform.Find("Guide posts and markings").GetComponent<MeshFilter>();
                    batch.sharedMesh=paint=Decals(batch.sharedMesh);
                }
                else if(root.name=="Afternoon sun") sun=root.GetComponent<Light>();
                else if(root.name=="Main Camera") eye=root.GetComponent<Camera>();
                else root.SetActive(false);
            }
            if(!eye || !sun || !paint) throw new InvalidOperationException("Missing test track, sun or camera.");
            // Raking light reveals the short ruts, crests and bank in plan view.
            sun.transform.rotation=Quaternion.Euler(19,-32,0);
            sun.intensity=2.25f;
            sun.shadows=LightShadows.None;
            eye.enabled=false;
            eye.scene=preview;
            eye.orthographic=true;
            eye.orthographicSize=(H+2*Border)*.5f/Density;
            eye.nearClipPlane=.1f;
            eye.farClipPlane=100;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=Color.magenta;
            eye.transform.rotation=Quaternion.LookRotation(Vector3.down,Vector3.left);
            eye.allowHDR=false;
            eye.allowMSAA=false;
            eye.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            tile=new RenderTexture(W+Border*2,H+Border*2,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            tile.Create();
            eye.aspect=(float)tile.width/tile.height;
            sheet=new Texture2D(Cols*W,Rows*H,TextureFormat.RGB24,false);
            // The first request in a cold editor can just initialize URP.
            var shot=new UniversalRenderPipeline.SingleCameraRequest { destination=tile };
            eye.transform.position=new Vector3(32,45,40);
            RenderPipeline.SubmitRenderRequest(eye,shot);
            for(int row=0;row<Rows;row++)
            for(int col=0;col<Cols;col++)
            {
                // +Z points right. ReadPixels starts at bottom left, so X decreases by row.
                var center=new Vector3(32+(Rows*.5f-row-.5f)*H/Density,45,40+(col+.5f-Cols*.5f)*W/Density);
                eye.transform.position=center;
                RenderPipeline.SubmitRenderRequest(eye,shot);
                RenderTexture.active=tile;
                sheet.ReadPixels(new Rect(Border,Border,W,H),col*W,row*H,false);
                float tileLow=1,tileHigh=0;
                for(int i=0;i<W;i+=8)
                for(int j=0;j<H;j+=8)
                {
                    float luminance=sheet.GetPixel(col*W+i,row*H+j).g;
                    tileLow=Mathf.Min(tileLow,luminance);
                    tileHigh=Mathf.Max(tileHigh,luminance);
                }
                if(tileHigh-tileLow<.04f) throw new InvalidOperationException($"Empty tile {col},{row}");
                Debug.Log($"AERIAL tile={col},{row} centre={center} crop={W}x{H}");
            }
            sheet.Apply(false);
            float low=1,high=0;
            foreach(var pixel in sheet.GetPixels32())
            {
                if(pixel.r>240 && pixel.b>240 && pixel.g<25) throw new InvalidOperationException("Missing ground in capture");
                low=Mathf.Min(low,pixel.g/255f);
                high=Mathf.Max(high,pixel.g/255f);
            }
            if(high-low<.08f) throw new InvalidOperationException("Blank aerial capture.");
            // Keep the full-colour mosaic for capture QA. A red filter lifts
            // the warm wheel paths against the surrounding grey-brown earth.
            Directory.CreateDirectory("Builds/QA");
            File.WriteAllBytes("Builds/QA/test-world-aerial.png",sheet.EncodeToPNG());
            var pixels=sheet.GetPixels32();
            for(int i=0;i<pixels.Length;i++)
            {
                var p=pixels[i];
                float v=Mathf.Clamp(.174f+.007f*(p.r-126)+.004f*(p.g-116),.055f,.94f);
                pixels[i]=new Color32((byte)(255*v*(.38f+.42f*v)),(byte)(255*v+8),(byte)(255*v*(.67f+.23f*v)),255);
            }
            sheet.SetPixels32(pixels);
            sheet.Apply(false);
            File.WriteAllBytes(Path,sheet.EncodeToPNG());
            AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
            importer.maxTextureSize=4096;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Trilinear;
            importer.mipmapEnabled=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            Debug.Log($"AERIAL stitched={sheet.width}x{sheet.height} range={low:F2}..{high:F2}");
        }
        finally
        {
            RenderTexture.active=previous;
            EditorSceneManager.ClosePreviewScene(preview);
            if(tile) { tile.Release(); Object.DestroyImmediate(tile); }
            if(sheet) Object.DestroyImmediate(sheet);
            if(paint) Object.DestroyImmediate(paint);
        }
    }
}
