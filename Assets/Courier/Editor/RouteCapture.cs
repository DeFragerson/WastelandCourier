using System;
using System.IO;
using Courier;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Stitch the static course and its roadside scenery from an isolated preview.
// Game state (including truck, player, cargo, time and weather) stays out of the atlas.
public static class RouteCapture
{
    const string Path = "Assets/Courier/Resources/TestWorldAtlas.png";
    const int Cols=4, Rows=3, Density=14, Border=16;
    const int W=RouteMap.AtlasWidth*Density/Cols, H=RouteMap.AtlasHeight*Density/Rows;

    [MenuItem("Courier/Capture test world map")]
    public static void Bake()
    {
        if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
            throw new InvalidOperationException("The aerial camera needs a graphics device. Omit -nographics.");
        var preview=EditorSceneManager.OpenPreviewScene("Assets/Scenes/HaulTest.unity");
        var previous=RenderTexture.active;
        RenderTexture tile=null;
        Texture2D sheet=null;
        bool course=false, valley=false;
        try
        {
            Camera eye=null;
            Light sun=null;
            foreach(var root in preview.GetRootGameObjects())
            {
                if(root.name=="Proving ground") course=true;
                else if(root.name=="Dry valley") valley=true;
                else if(root.name=="Afternoon sun") sun=root.GetComponent<Light>();
                else if(root.name=="Main Camera") eye=root.GetComponent<Camera>();
                else root.SetActive(false);
            }
            if(!eye || !sun || !course || !valley) throw new InvalidOperationException("Missing test track, scenery, sun or camera.");
            // Raking light reveals the short ruts, crests and bank in plan view.
            sun.transform.rotation=Quaternion.Euler(42,-32,0);
            sun.intensity=1.6f;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.82f;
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
            Vector3 origin=new(RouteMap.Origin.y,32,RouteMap.Origin.x);
            eye.transform.position=origin;
            RenderPipeline.SubmitRenderRequest(eye,shot);
            for(int row=0;row<Rows;row++)
            for(int col=0;col<Cols;col++)
            {
                // +Z points right. ReadPixels starts at bottom left, so X decreases by row.
                var center=origin+new Vector3((Rows*.5f-row-.5f)*H/Density,0,(col+.5f-Cols*.5f)*W/Density);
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
            Directory.CreateDirectory("Builds/QA");
            var png=sheet.EncodeToPNG();
            File.WriteAllBytes("Builds/QA/test-world-aerial.png",png);
            File.WriteAllBytes(Path,png);
            AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
            importer.maxTextureSize=4096;
            importer.npotScale=TextureImporterNPOTScale.None;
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
        }
    }
}
