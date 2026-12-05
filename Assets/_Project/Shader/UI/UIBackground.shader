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

              float hash21(float2 p)
              {
                  p = frac(p * float2(123.34, 456.21));
                  p += dot(p, p + 45.32);
                  return frac(p.x * p.y);
              }

              float2 hash22(float2 p)
              {
                float n = hash21(p);
                return float2(n, hash21(p + n + 17.17));
              }

              float vnoise(float2 p)
              {
                 float2 i = floor(p);
                 float2 f = frac(p);
                 
                 float2 u = f * f * (3.0 -2.0 * f); //エルミート補間
             
                 // マスの 4つの角のでたらめな数
                 float a = hash21(i);                        // 左下
                 float b = hash21(i + float2(1.0, 0.0));     // 右下
                 float c = hash21(i + float2(0.0,1.0));      // 左上
                 float d = hash21(i + float2(1.0,1.0));      // 右上

                 // 下の辺で横に混ぜる → 上の辺で横に混ぜる → その 2つを縦に混ぜる
                 return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);

              }
              
              // 細かさの違うノイズを 5枚重ねる（雲のような模様になる）
              float fbm(float2 p)
              {
                 float v = 0.0;  // 合計
                 float a = 0.5;  // 今の 1枚の強さ

                 for(int k = 0; k < 5; k++)
                 {
                    v += a * vnoise(p);                // 1枚足す
                    p = p * 2.03 + float2(1.7, 9.2);   // 次の1枚は約2倍細かく場所もずらす
                    a *= 0.5;                          // 次の1枚は強さを半分に
                 }

                 return v;
              }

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
                
                // ----- 2. 星雲（青）-----
                float blue = fbm(p * 1.4 + float2(t * 0.02, -t * 0.01));
                col += float3(0.08, 0.16, 0.28) * blue * blue * 2.2;

                // ----- 3. 星雲（オレンジ）-----
                float orange = fbm(p * 2.1 - float2(t * 0.015, 0.0) + 5.0);
                col += float3(0.30, 0.12, 0.06) * orange * orange * orange * 2.5;
                
                // ----- 4. 星 -----
                float2 sp = p * 70.0;   // 画面を細かいマス目に区切った座標
                float2 si = floor(sp);
                float h = hash21(si);
                
                if(h > 0.982)
                {
                    // 星の位置をマスの真ん中から少しずらす（−0.5〜0.5）
                    float2 o = hash22(si + 7.0) - 0.5;

                    // このピクセルから星の中心までの距離
                    float d = length(frac(sp) - 0.5 - o * 0.5); //-0.25 ~ 0.25

                    // 瞬き（0〜1 をゆっくり行ったり来たりする）
                    float twinkle = 0.5 + 0.5 * sin(t * 2.0 + h * 80.0);

                    // 中心に近いほど明るい、白っぽい点を足す
                    col += float3(0.9, 0.95, 1.0) * smoothstep(0.15, 0.0, d) * twinkle;
                }

                // ----- 5. 奥へ流れるグリッド（床）-----
                float horizon = -0.08 + _Horizon; // 地平線の高さ（画面の真ん中より少し下）

                // 地平線より下のピクセルだけ、床を描く
                if(p.y < horizon)
                {
                    // このピクセルに写っている床が、どれだけ奥にあるか
                    float z = 0.35 / (horizon - p.y);

                    // 床の上の座標（横、奥行き）。奥行きに時間を足して、床を流す
                    float2 g = float2(p.x * z, z + t * 0.8);
                    
                    // 一番近い線までの距離（0 = 線の上）
                    float2 gf = abs(frac(g) - 0.5);
                    float toLine = min(gf.x, gf.y);

                    // 線の太さ（奥ほど太くして、細くなりすぎないようにする）
                    float lw = min(0.003 * z * z + 0.015, 0.5);
                   
                    // 線の上なら 1、離れると 0。奥ほど暗くする
                    float gridLine = (1.0 - smoothstep(lw * 0.5, lw, toLine))
                                     * exp(-z * 0.10);

                    col += float3(0.2, 0.6, 0.9) * gridLine * 0.6;
                }

                // ----- 6. 地平線の光 -----
                col += float3(0.3, 0.5, 0.9) * exp(-abs(p.y - horizon) * 25.0) * 0.35;

                // ----- 7. ビネット（画面の端を暗くする）----- 
                col *= smoothstep(1.35, 0.2, length(p));

                #ifndef UNITY_COLORSPACE_GAMMA
                col = GammaToLinearSpace(col);
                #endif
                
                // 色味をつける（戦闘画面では赤くする）
                // ※ Unity が Tint を Linear に変換してから渡してくるので、変換の後に掛ける
                col *= _Tint.rgb;

              
                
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
