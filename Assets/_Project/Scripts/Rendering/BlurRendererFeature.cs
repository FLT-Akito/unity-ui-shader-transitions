using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

public class BlurRendererFeature : ScriptableRendererFeature
{
    [SerializeField] Material blurMaterial;
    [SerializeField, Range(1, 8)] int downsample = 4;   // 何分の1に縮めるか
    [SerializeField, Range(0.5f,4f)] float radius = 2f; // ぼかしの広がり

    BlurPass pass;

    // 最初に1回呼ばれる
    public override void Create()
    {
        pass = new BlurPass();
        pass.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        pass.requiresIntermediateTexture = true;
    }

    // 毎フレーム、カメラごとに呼ばれる
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if(blurMaterial == null) return;
        if(renderingData.cameraData.cameraType != CameraType.Game) return;
        if(Shader.GetGlobalFloat(BlurPass.BlurAmountId) <= 0.001f) return;

        pass.Setup(blurMaterial,downsample,radius);
        renderer.EnqueuePass(pass);
    }

    // 実際の加工の手順（4つのパス）を Render Graph に書き込む部分 
    class BlurPass : ScriptableRenderPass
    {
        public static readonly int BlurAmountId = Shader.PropertyToID("_BlurAmount");
        static readonly int BlurTexelId = Shader.PropertyToID("_BlurTexel");
        static readonly int BlurRadiusId = Shader.PropertyToID("_BlurRadius");
        static readonly int BlurTexId = Shader.PropertyToID("_BlurTex");
        static readonly int SourceTexelId = Shader.PropertyToID("_SourceTexel");

        // シェーダーの Pass の番号（上から 0, 1, 2, 3）
        const int PassDownsample = 0;
        const int PassHorizontal = 1;
        const int PassVertical = 2;
        const int PassComposite = 3;

        Material material;
        int downsample;
        float radius;

        // 1つのパスで使うデータをまとめる入れ物
        private class PassData
        {
            public TextureHandle source;
            public TextureHandle blurred;
            public Material material;
            public int passIndex;
        }

        public void Setup(Material material, int downsample, float radius)
        {
           this.material = material;
           this.downsample = downsample;
           this.radius = radius;    
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceDate = frameData.Get<UniversalResourceData>();
            if(resourceDate.isActiveTargetBackBuffer) return;

            // 1. カメラが描いた絵
            TextureHandle source = resourceDate.activeColorTexture;

            // 2. 結果を入れる絵（カメラと同じ大きさ）を用意する
            TextureDesc fullDesc = renderGraph.GetTextureDesc(source);
            fullDesc.name = "BlurResult";
            fullDesc.clearBuffer = false;
            fullDesc.msaaSamples = MSAASamples.None;
            TextureHandle result = renderGraph.CreateTexture(fullDesc);

            // 3. 縮めた絵を2枚用意する（横ぼかしと縦ぼかしで交互に使う）
            TextureDesc smallDesc = fullDesc;
            smallDesc.sizeMode = TextureSizeMode.Explicit;
            smallDesc.width = Mathf.Max(1, fullDesc.width / downsample);
            smallDesc.height = Mathf.Max(1, fullDesc.height / downsample);
            smallDesc.name = "BlurSmallA";

            TextureHandle smallA = renderGraph.CreateTexture(smallDesc);
            smallDesc.name = "BlurSmallB";

            TextureHandle smallB = renderGraph.CreateTexture(smallDesc);

            // 4. シェーダーに値を渡す
            material.SetVector(BlurTexelId,new Vector4(1f/smallDesc.width,
                               1f/smallDesc.height,0,0));

            material.SetFloat(BlurRadiusId,radius);

            // 元の絵の 1 ピクセルの大きさ（Downsample パスで使う）            
            material.SetVector(SourceTexelId,new Vector4(1f/fullDesc.width,  
                               1f/fullDesc.height,0,0)); 

            // 5. パス1〜3：縮める → 横にぼかす → 縦にぼかす  
            AddBlitPass(renderGraph,"Blur Downsample", source, smallA,
                        PassDownsample);
            
            AddBlitPass(renderGraph, "Blur Horizontal", smallA, smallB, 
                         PassHorizontal);

            AddBlitPass(renderGraph, "Blur Vertical",smallB,smallA,
                        PassVertical);

            // 6. パス4：元の絵とぼけた絵を混ぜて、result に描く
            using (var builder = renderGraph.AddRasterRenderPass<PassData>
                                             ("Blur Composite", out var data))
            {
                data.source = source;
                data.blurred = smallA;
                data.material = material;
                data.passIndex = PassComposite;

                builder.UseTexture(source);
                builder.UseTexture(smallA);
                builder.SetRenderAttachment(result, 0);

                builder.SetRenderFunc((PassData d, RasterGraphContext context) =>
                {
                    RTHandle blurredRT =d.blurred; 
                    d.material.SetTexture(BlurTexId,blurredRT);
                    Blitter.BlitTexture(context.cmd,d.source,
                               new Vector4(1,1,0,0), d.material, d.passIndex);
                });
            }

            // 7. これ以降は result を「カメラの絵」として使ってもらう
            resourceDate.cameraColor = result;
        }

        // 「source の絵を、material の passIndex 番のパスで、destination に描く」を登録する
        void AddBlitPass(RenderGraph renderGraph, string passName, TextureHandle source
                         ,TextureHandle destination, int passIndex)
        {
           using(var builder = renderGraph.AddRasterRenderPass<PassData>(passName,
                                  out var data))
            {
                data.source = source;
                data.material = material;
                data.passIndex = passIndex;

                builder.UseTexture(source);
                builder.SetRenderAttachment(destination,0);

                builder.SetRenderFunc((PassData d, RasterGraphContext context) =>
                {
                    Blitter.BlitTexture(context.cmd, d.source,
                                    new Vector4(1,1,0,0),d.material,d.passIndex); 
                });
            } 
        }
    }
}
