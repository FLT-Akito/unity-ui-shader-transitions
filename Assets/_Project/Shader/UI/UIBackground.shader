Shader "Portfolio/UIBackground"
{
   Properties
   {
       [PerRendererData] _MainTex ("Sprite Texture",2D) = "white"{}
       _Color ("Vertex Tint",Color) =(1,1,1,1)

      // 背景用のプロパティ
      _Tint ("Tint", Color) = (1,1,1,1)
      _Horizon ("Horizon", Range(-0.4,0.4)) = 0
      _Speed ("Speed", Float) = 1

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

        Cull off
        Lighting off
        ZWrite off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"

            CGPROGRAM
              #pragma vertex vert
              #pragma fragment frag
              #pragma target 3.0

              #include "UnityCG.cginc"
              #include "UnityUI.cginc"

              #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
              #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

              struct appdata_t
              {
                 float4 vertex : POSITION;
                 float4 color  : COLOR;
                 float2 texcoord : TEXCOORD0;
                 UNITY_VERTEX_INPUT_INSTANCE_ID
              };

              struct v2f
              {
                 float4 vertex : SV_POSITION;
                 float4 color  : COLOR;
                 float2 texcoord : TEXCOORD0;
                 float4 worldPosition : TEXCOORD1;
                 float4 mask : TEXCOORD2;
                 UNITY_VERTEX_OUTPUT_STEREO
              };

              sampler2D  _MainTex;
              fixed4 _Color;
              fixed4 _TextureSampleAdd;
              float4 _ClipRect;
              float4 _MainTex_ST;
              float _UIMaskSoftnessX;
              float _UIMaskSoftnessY;
              int _UIVertexColorAlwaysGammaSpace;

              //（Properties と同じ名前の変数を用意する）
              fixed4 _Tint;
              float _Horizon;
              float _Speed;

              // ===== ここにパート2（ノイズ関数）を入れる =====

              v2f vert(appdata_t v)
              {
                 v2f OUT;
                 UNITY_SETUP_INSTANCE_ID(v);
                 UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                 float4 vPosition = UnityObjectToClipPos(v.vertex);
                 OUT.worldPosition = v.vertex;
                 OUT.vertex = vPosition;

                 float2 pixelSize = vPosition.w;
                 pixelSize /= float2(1,1) * abs(mul((float2x2)UNITY_MATRIX_P, 
                                                    _ScreenParams.xy));

                 float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                 OUT.texcoord = TRANSFORM_TEX(v.texcoord.xy, _MainTex);
                 OUT.mask = float4(v.vertex.xy * 2 - clampedRect.xy - clampedRect.zw,
                    0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + 
                    abs(pixelSize.xy)));

                if(_UIVertexColorAlwaysGammaSpace)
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
                float2 uv = IN.texcoord;

                // 縦横比（横 ÷ 縦）。背景は全画面なので画面サイズから求める
                float aspect = _ScreenParams.x / _ScreenParams.y;

                // 画面の中心を (0,0) にして、横だけ縦横比を掛けた座標
                float2 p = (uv - 0.5) * float2(aspect, 1.0);

                 // 経過時間
                 float t = _Time.y * _Speed;

                // ----- 1. 下地のグラデーション 
                float3 col = lerp(float3(0.02,0.03,0.06), float3(0.05,0.07,0.13),uv.y);

                // ===== ここにパート3（星雲・星・グリッド・ビネット）を入れる =====

                // 色味をつける（戦闘画面では赤くする）
                col *= _Tint.rgb;

                #ifndef UNITY_COLORSPACE_GAMMA
                col = GammaToLinearSpace(col);
                #endif
                
                half4 color = half4(col, 1.0) * IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.mask.xy))
                          * IN.mask.zw);
                color.a *= m.x * m.y;
                #endif
                
                #ifdef UNITY_UI_ALPHACLIP
                clip (color.a - 0.001);
                #endif

                color.rgb *= color.a;

                return color;
            }
            ENDCG
        }
    }

}
