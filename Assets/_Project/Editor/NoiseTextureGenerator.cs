using System.IO;
using Unity.VisualScripting.YamlDotNet.Core.Tokens;
using UnityEditor;
using UnityEngine;

public static class NoiseTextureGenerator
{
    const int Size = 512;
    const string SavePath = "Assets/_Project/Textures/T_Noise.png";

    [MenuItem("Tools/Portfolio/Create Noise Texture")]
    static void Create()
    {
        var values = new float[Size * Size];
        float min = float.MaxValue;
        float max = float.MinValue;

        // ピクセルごとに、細かさの違うノイズを4枚重ねた値を作る
        for(int y = 0; y < Size; y++)
        {
            for(int x = 0; x < Size; x++)
            {
                float value = 0f;
                float amplitube = 1f; //重ねる強さ
                float frequency = 4f; //模様の細かさ

                for(int octave = 0; octave < 4; octave++)
                {
                    float u = x / (float)Size * frequency + octave * 31.7f;
                    float v = y / (float)Size * frequency +octave * 17.3f;
                    value += Mathf.PerlinNoise(u,v) * amplitube;

                    amplitube *= 0.5f;
                    frequency *= 2f;
                }

                values[y * Size + x] = value;
                if(value < min) min = value;
                if(value > max) max = value;
            }
        }

        // 一番暗いところが 0、一番明るいところが 1 になるようにそろえる
        var texture = new Texture2D(Size,Size,TextureFormat.RGB24,false);
        var pixels = new Color[Size * Size];
        
        for(int i = 0; i < pixels.Length; i++)
        {
            float n = (values[i] - min) / (max - min);
            pixels[i] = new Color(n,n,n);
        }

        texture.SetPixels(pixels);
        texture.Apply();

        File.WriteAllBytes(SavePath,texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.Refresh();

        Debug.Log("ノイズ画像を作成しました: " + SavePath);
    }
}
