
Shader "Portfolio/UIPowerOn"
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

                float stepX = smoothstep(0.0, 0.3, t);    // 0〜0.3：点が横に伸びて横線になる
                float stepY = smoothstep(0.3, 0.8, t);    // 0.3〜0.8：横線が縦に伸びて画面になる

                // 始まりの点・横線の太さは、UIPowerOff の最後と同じにする
                float scaleX = lerp(0.002, 1.0, stepX);
                float scaleY = lerp(0.004, 1.0, stepY);

                float2 c = IN.texcoord - 0.5;
                float2 uv = c / float2(scaleX, scaleY) + 0.5;

                float inside = step(0.0, uv.x) * step(uv.x, 1.0)
                             * step(0.0, uv.y) * step(uv.y, 1.0);

                // UIPowerOff の stepY・stepX を逆にしたもの（横線の強さ・点の強さ）
                float lineAmount = 1.0 - stepY;
                float dotAmount = 1.0 - stepX;

                // 開いた穴：青白く焼けた色から、透明（後ろのメニューが見える）に変わる
                float white = lineAmount;
                fixed4 curtain = fixed4(0,0,0,1);
                fixed4 hole = fixed4(half3(0.9, 0.97, 1.0) * white * (1.0 + lineAmount * 1.2), white);

                fixed4 color = lerp(curtain, hole, inside);

                // 横線の光・中心の点の光（UIPowerOff と同じ式）
                float glowY = exp(-abs(c.y) * lerp(300.0, 60.0, lineAmount)) * lineAmount;
                float glowX = 1.0 - smoothstep(scaleX * 0.5, scaleX * 0.5 + 0.05, abs(c.x));
                float dotGlow = exp(-length(c * float2(_Aspect, 1.0)) * 40.0) * dotAmount;
                color.rgb += half3(0.5, 0.8, 1.0) * (glowY * glowX * 0.8 + dotGlow * 1.5);

                // 走査線（UIPowerOff と同じ）
                color.rgb *= 1.0 - lineAmount * 0.08 * (0.5 + 0.5 * sin(IN.vertex.y * 3.14159));

                return color;
            }
        ENDCG
        }
    }
}
