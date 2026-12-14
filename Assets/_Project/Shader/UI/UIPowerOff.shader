
Shader "Portfolio/UIPowerOff"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Progress ("Progress", Range(0,1)) = 0
        _Aspect ("Aspect", Float) = 1.78        // 画面の横÷縦（C# が毎フレーム上書きする）

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255

        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP


            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord  : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4  mask : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;
            
            //（Properties と同じ名前の変数を用意する）
            float _Progress;
            float _Aspect;      // 画面の横÷縦

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                float4 vPosition = UnityObjectToClipPos(v.vertex);
                OUT.worldPosition = v.vertex;
                OUT.vertex = vPosition;

                float2 pixelSize = vPosition.w;
                pixelSize /= float2(1, 1) * abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));

                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                float2 maskUV = (v.vertex.xy - clampedRect.xy) / (clampedRect.zw - clampedRect.xy);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
                OUT.mask = float4(v.vertex.xy * 2 - clampedRect.xy - clampedRect.zw, 0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize.xy)));


                if (_UIVertexColorAlwaysGammaSpace)
                {
                    if(!IsGammaSpace())
                    {
                        v.color.rgb = UIGammaToLinear(v.color.rgb);
                    }
                }

                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float t = _Progress;

                 // 1. 今どの区間にいるか（それぞれ 0〜1）
                 float stepY = smoothstep(0.0, 0.45, t);      // 0〜0.45：縦に縮む
                 float stepX = smoothstep(0.45, 0.85, t);     // 0.45〜0.85：横に縮む
                 float stepFade = smoothstep(0.88, 1.0, t);   // 0.88〜1：消える
                
                // 2. 縦と横の大きさ（進む型）
                float scaleY = lerp(1.0, 0.004, stepY);
                float scaleX = lerp(1.0, 0.002, stepX);

                // 3. 画面の中心からのずれ c を、縮めた大きさで割って、読む場所 uv にする（画面が縮んで見える）
                float2 c = IN.texcoord - 0.5;
                float2 uv = c / float2(scaleX, scaleY) + 0.5;

                // 4. 画面の外にはみ出した場所は 0、画面の中は 1
                float inside = step(0.0, uv.x) * step(uv.x, 1.0)
                             * step(0.0, uv.y) * step(uv.y, 1.0);

                // 5. 縮める前の画面の色を取る
                half3 color = tex2D(_MainTex, uv).rgb;

                // 6. 縮むほど青白くして、明るさを最大 2.2 倍にする（焼き切れる感じ）。外は黒
                color = lerp(color, half3(0.9, 0.97, 1.0), stepY * 0.8) * (1.0 + stepY * 1.2);
                color *= inside;

                // 7. 横線の光：横線（c.y = 0）から上下に離れるほど弱くなる光
                //    縮み始めは細く鋭く（300）、横線になるころには太くにじむ（60）
                float glowY = exp(-abs(c.y) * lerp(300.0, 60.0, stepY)) * stepY;
                //    横は、今の横線の長さ（scaleX の半分）より外で消す
                float glowX = 1.0 - smoothstep(scaleX * 0.5, scaleX * 0.5 + 0.05, abs(c.x));

                // 8. 中心の点の光：横に縮む間だけ光る。_Aspect を掛けて丸くする
                float dotGlow = exp(-length(c * float2(_Aspect, 1.0)) * 40.0) * stepX;

                color += half3(0.5, 0.8, 1.0) * (glowY * glowX * 0.8 + dotGlow * 1.5);

                // 9. 走査線：1ピクセルおきに少し暗くする（縮むほど強く、最大 8%）
                color *= 1.0 - stepY * 0.08 * (0.5 + 0.5 * sin(IN.vertex.y * 3.14159));

                // 10. 最後にさっと暗くして消す
                color *= 1.0 - stepFade;

                return fixed4(color,1);
            }
        ENDCG
        }
    }
}
