using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;

namespace Courier
{
    // Camera-local grade leaves the editor, other scenes and text overlays alone.
    public sealed class CourierGrade : MonoBehaviour
    {
        sealed class GradePass : ScriptableRenderPass
        {
            readonly Material grade;
            public GradePass(Material material)
            {
                grade = material;
                requiresIntermediateTexture = true;
                ConfigureInput(ScriptableRenderPassInput.Depth);
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var data = frame.Get<UniversalResourceData>();
                if (data.isActiveTargetBackBuffer) return;
                var source = data.activeColorTexture;
                var desc = graph.GetTextureDesc(source);
                var native = desc.CalculateFinalDimensions();
                var grid = PixelGrid.Size(native.x,native.y,HaulTrial.Options.pixelHeight);
                desc.clearBuffer = false;
                desc.name = "Courier display";
                var pixels = desc;
                pixels.name = "Courier print";
                pixels.sizeMode = TextureSizeMode.Explicit;
                pixels.width = grid.x;
                pixels.height = grid.y;
                pixels.useDynamicScale = pixels.useDynamicScaleExplicit = false;
                pixels.filterMode = FilterMode.Point;
                var output = graph.CreateTexture(pixels);
                using (var builder=graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source,output,grade,0),
                    passName:"Courier clouds and ordered dither",returnBuilder:true))
                {
                    if (data.cameraDepthTexture.IsValid()) builder.UseTexture(data.cameraDepthTexture);
                }
                // Apply the Bayer matrix in the small target, then expand entire
                // colour cells once. IMGUI and interaction hints draw afterwards.
                if(grid!=native)
                {
                    var display = graph.CreateTexture(desc);
                    graph.AddBlitPass(output,display,Vector2.one,Vector2.zero,
                        filterMode:RenderGraphUtils.BlitFilterMode.ClampNearest,
                        passName:"Courier point upscale");
                    output = display;
                }
                data.cameraColor = output;
            }
        }

        public bool Covered { get; set; }
        Camera view;
        WeatherSystem weather;
        Material material;
        GradePass pass;
        void OnEnable()
        {
            view = GetComponent<Camera>();
            material = CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("CourierGrade"));
            weather = GetComponent<WeatherSystem>();
            pass = new GradePass(material);
            RenderPipelineManager.beginCameraRendering += Draw;
        }
        void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (camera!=view || Covered) return;
            if(weather)
            {
                var fog=weather.DistanceTint;
                material.SetVector("_Distance",new Vector4(fog.r,fog.g,fog.b,weather.Extinction));
            }
            material.SetFloat("_DitherLevel",HaulTrial.Options.dithering);
            material.SetFloat("_Film",HaulTrial.Options.postProcessing ? 1 : 0);
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            CoreUtils.Destroy(material);
        }
    }
}
