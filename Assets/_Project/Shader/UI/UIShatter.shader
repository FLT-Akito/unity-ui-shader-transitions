Shader "Portfolio/UIShatter"
{
    Properties
    {
       [PerRendererData] _MainTex ("Captured Screen", 2D) = "white" {}
       _Progress ("Progress", Range(0,1)) = 0
       _Impact ("Impact Point", Vector) = (0.5,0.5,0,0)
       _Aspect ("Aspect", Float) = 1.78
       _FlashColor ("Flash Color", Color) = (1, 1, 1, 1)
       _CellCount ("Cell Count", Float) = 7
       _CrackColor ("Crack Color", Color) = (0.85, 0.95, 1, 1)
       _ImpactColor ("Impact Color", Color) = (0.6, 0.8, 1, 1)
       _Gravity ("Gravity", Vector) = (0, 1, 0, 0)
       _RimColor ("Rim Color", Color) = (0.7, 0.85, 1, 1)   // 落ちる破片のふちの光の色
    }

    SubShader
    {
      Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "IgnoreProjector"="True"
        }

        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float2 texcoord  : TEXCOORD0;
            };
            
            struct v2f
            {
                float4 vertex   : SV_POSITION;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            float _Progress;
            float4 _Impact;
            float _Aspect;
            fixed4 _FlashColor;
            float  _CellCount;
            fixed4 _CrackColor;
            fixed4 _ImpactColor;
            float4 _Gravity;
            fixed4 _RimColor;

              // 位置から 0〜1 の乱数を作る（同じ位置なら毎回同じ値）
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // 位置から 0〜1 の乱数を2つ作る
            float2 Hash22(float2 p)
            {
                float n = Hash21(p);
                return float2(n, Hash21(p + n + 17.17));
            }

            // p が入っている破片の番号を返す（一番近い種があるマスの番号）
            float2 CellOf(float2 p)
            {
                float2 n = floor(p);
                float2 f = frac(p);

                float2 id = n;
                float minDist = 8.0;

                [unroll] for (int j = -1; j <= 1; j++)
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float2 g = float2(i, j);
                    float2 r = g + Hash22(n + g) - f;
                    float d = dot(r, r);

                    if(d < minDist)
                    {
                        minDist = d;
                        id = n + g;
                    }
                }

                return id;
            }

            // p から、一番近い破片の境目までの距離を返す
            float CellEdge(float2 p)
            {
                float2 n = floor(p);
                float2 f = frac(p);

                //一番近い種を探す
                float2 nearCell = float2(0,0); // 一番近い種があるマス（n からのずれ）
                float2 nearSeed = float2(0,0); // 自分から、一番近い種まで
                float minDist = 8.0;

                [unroll] for (int j = -1; j <= 1; j++)
                [unroll] for (int i = -1; i <= 1; i++)
                {
                    float2 g = float2(i, j);
                    float2 r = g + Hash22(n + g) - f;
                    float d = dot(r, r);

                    if(d < minDist)
                    {
                        minDist = d;
                        nearSeed = r;
                        nearCell = g;
                    }
                }

                //一番近い種と、ほかの種との境目までの距離を調べる
                float edgeDist = 8.0;

                [unroll] for (int y = -2; y <= 2; y++)
                [unroll] for (int x = -2; x <= 2; x++)
                {
                    float2 g = nearCell + float2(x, y);
                    float2 r = g + Hash22(n + g) - f;

                    // 一番近い種そのものは飛ばす
                    float2 diff = r - nearSeed;
                    if(dot(diff, diff) > 0.00001)
                    {
                        float2 mid = 0.5 * (nearSeed + r); // 2つの種のまん中
                        float2 dir = normalize(diff);  // 一番近い種 → ほかの種 の向き
                        edgeDist = min(edgeDist, dot(mid, dir));
                    }
                }

                return edgeDist;
            }
            
            // 破片 id が、progress（0〜1）の時点でどれだけ動いたかを返す（単位はマス）
            float2 ShardOffset(float2 id, float progress, float2 impact)
            {
                float2 center = id + Hash22(id);
                float2 away = center - impact;
                float len = length(away) + 0.001; //0.001を足しているのは0で割らないようにするため
                float rand = Hash21(id + 3.1);

                // 衝撃点から遠い破片ほど、遅れて動き出す
                float shardTime = max(progress * 1.4 - len * 0.06, 0.0);
                
                // 外へ飛ぶ動き（一定の速さ）
                float2 outward = away / len * shardTime * (1.5 + rand * 2.5);

                // 落ちる動き（だんだん速くなる）
                float2 fall = _Gravity.xy * shardTime * shardTime
                              * (5.0 + rand * 5.0);

                return outward + fall;                              
            }

            v2f vert(appdata_t v)
            {
               v2f OUT;
               OUT.vertex = UnityObjectToClipPos(v.vertex);
               OUT.texcoord = v.texcoord;
               return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                float t = _Progress;
                
                // ひびの進み具合（t = 0.12 で 0、t = 0.38 で 1）
                float crack = saturate((t - 0.12) / 0.26);

                //破片が飛ぶ進み具合（t = 0.38 で 0、t = 1 で 1）
                float breakProgress = saturate((t - 0.38)/ 0.62);

                // 揺れの強さ（ひびが半分届いたときに一番強い）
                float shake = crack * (1.0 - crack) * 4.0 * (1.0 - breakProgress);
                
                // 1秒に30回変わるランダムなずれ（-0.5〜0.5）
                float frame = floor(_Time.y * 30.0);
                float2 jitter = float2(Hash21(float2(frame, 1.0)),
                                       Hash21(float2(frame, 2.0))) - 0.5;
                
                // 読む位置をずらす
                uv += jitter * 0.012 * shake;

                //撮った絵の色を読む
                float3 color = tex2D(_MainTex, uv).rgb;

                // uv を、縦に _CellCount 個のマス目の座標に直す
                float2 scale = float2(_Aspect, 1.0) * _CellCount;
                float2 P = uv * scale;

                 // このピクセルが入る破片の番号
                float2 id = CellOf(P);

                // Pilot の位置（_Impact）までの距離。単位はマス
                float2 impact = _Impact.xy * scale;
                float distImpact = length(P - impact);
                
                // ===== 破片が飛ぶ（t ≥ 0.38） =====
                if(breakProgress > 0.0)
                {
                     // 今この場所に来ている破片の番号を、4回かけて逆算する
                     float2 shardId = id;
                     [unroll]for(int k = 0; k < 4; k++)
                     {
                        shardId = CellOf(P - ShardOffset(shardId, breakProgress,
                                         impact));
                     }

                     // その破片が元あった場所
                     float2 offset = ShardOffset(shardId, breakProgress, impact);
                     float2 Q = P - offset;

                     // 元の場所が別の破片なら、ここは破片の隙間 → 透明
                     if(any(CellOf(Q) != shardId))
                     {
                        return fixed4(0,0,0,0);
                     }

                     // 元の場所が画面の外なら透明
                     float2 shardUV = Q / scale;
                     if(any(shardUV < 0.0) || any(shardUV > 1.0))
                     {
                        return fixed4(0,0,0,0);
                     }

                     // 元の場所の色を、撮った絵から読む
                     float3 shardColor = tex2D(_MainTex, shardUV).rgb;

                    // 破片ごとに明るさを変える
                    float rand = Hash21(shardId + 3.1);
                    shardColor *= 0.85 + 0.3 * rand;

                    // 破片の縁を光らせる
                    float rim = 1.0 - smoothstep(0.0, 0.05, CellEdge(Q));
                    shardColor += _RimColor.rgb * rim * 0.6;

                      // 最後の方で消えていく（破片ごとに少しずらす）
                      float fade = 1.0 - smoothstep(0.55, 1.0, breakProgress +
                                                   rand * 0.15);

                    return fixed4(shardColor * fade, fade);
                }
                // 破片ごとに明るさを少しずらす（割れた感じを出す）
                color *= 1.0 + (Hash21(id + 3.1) - 0.5) * 0.14 * crack;

                // ひびの線
                float edge = CellEdge(P);
                float onEdge = 1.0 - smoothstep(0.0, 0.03, edge);
                float reach = crack * length(scale);
                float inReach = 1.0 - smoothstep(reach - 1.0, reach, distImpact);
                float strength = 0.25 + 0.75 * exp(-distImpact * 0.22);
                float crackLine = onEdge * inReach * strength;
                color = lerp(color, _CrackColor.rgb, crackLine * 0.9);

                // Pilot の位置の光
                color += _ImpactColor.rgb * exp(-distImpact * 1.2) * crack * 0.5;

                float x = (t - 0.08) / 0.025;
                float flash = exp(-x * x) * 0.85;
                color += _FlashColor.rgb * flash;

                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }
}
