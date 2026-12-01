Shader "Portfolio/Blur"
{   
    SubShader
    {
       Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        float4 _BlurTexel;   // 縮めた絵の 1 ピクセルの大きさ（UV）
        float  _BlurRadius;  // ぼかしの広がり
        float  _BlurAmount;  // 0 = ぼかしなし、1 = 一番ぼける
        TEXTURE2D(_BlurTex);

        // 真ん中と、そこから 1〜4 ピクセル離れた場所の「混ぜる割合」
        static const float weights[5] = {0.227027, 0.1945946, 0.1216216, 0.054054, 0.016216};

        // dir の方向に、前後 4 ピクセルずつ（合計 9 ピクセル）を混ぜる
        half4 Blur(float2 uv, float2 dir)
        {
            float2 stepUV = dir * _BlurTexel.xy * _BlurRadius * _BlurAmount;

            half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp,uv) * weights[0];
            for(int i = 1; i < 5; i++)
            {
                color += SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,
                          uv + stepUV * i) * weights[i];

                color += SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,
                          uv - stepUV * i) * weights[i];
            }
            return  color;
        }
        ENDHLSL

        // パス1：縮める（そのまま写すだけ。小さい絵に写すので自動で縮む）
        Pass
        {
            Name "Downsample"

            HLSLPROGRAM
            
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag (Varyings input) : SV_Target
            {
                return SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, input.texcoord);
            }
            
            ENDHLSL
        }

        // パス2：横にぼかす
        Pass
        {
            Name "BlurHorizontal"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

           half4 Frag(Varyings input) : SV_Target
           {
               return Blur(input.texcoord, float2(1,0));
           }
           ENDHLSL
        }

        // パス3：縦にぼかす
         Pass
        {
            Name "BlurVertical"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

           half4 Frag(Varyings input) : SV_Target
           {
               return Blur(input.texcoord, float2(0,1));
           }
           ENDHLSL
        }

        // パス4：元の絵とぼけた絵を混ぜる
         Pass
        {
            Name "Composite"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

           half4 Frag(Varyings input) : SV_Target
           {
              half4 sharp = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
              half4 blurred = SAMPLE_TEXTURE2D_X(_BlurTex, sampler_LinearClamp, input.texcoord);

              return lerp(sharp,blurred,_BlurAmount);
           }
           ENDHLSL
        }
    }
}
