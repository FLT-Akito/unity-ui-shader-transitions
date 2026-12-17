using System;
using UnityEngine;
using UnityEngine.UI;

// ハブの右の画面で、選んでいる演出を繰り返し再生する
public class HubPreview : MonoBehaviour
{
    [Serializable]
    class Effect
    {
        public Texture before; // 始まる前の画像
        public Texture during; // 演出の途中に後ろに出す画像（空なら after を使う）
        public Texture after;  // 終わった後の画像
        public Material material;
        public RectTransform mark;
        public Rect rect = new Rect(0,0,1,1);  // 演出をかける範囲（0〜1）
        public float duaration = 1f;
        public float hold = 1f; // 終わった後の画像を見せる長さ（秒）
    }

    [SerializeField] Effect[] effects;   

    [Header("映す所")]
    [SerializeField] RawImage front;     // 始まる前の画像
    [SerializeField] RawImage back;      // 終わった後の画像
    [SerializeField] RawImage cover;     // 最初に戻すときに重ねる

    const float wait = 0.7f;        // 始まる前に止まっている長さ（秒）
    const float coverTime = 0.35f;  // 最初に戻す長さ（秒）
    const float markTime = 0.5f;

    static readonly int ProgressID = Shader.PropertyToID("_Progress");
    static readonly int SrcRectID = Shader.PropertyToID("_SrcRect");
    static readonly int ImpactID = Shader.PropertyToID("_Impact");
    static readonly int GravityID = Shader.PropertyToID("_Gravity");

    Material material;

    int shown = -1;   // 今映している演出の番号
    float time;
    bool isStopped;

    void OnEnable()
    {
        time = 0;
    }

    void Update()
    {
        // 終了確認が出ている間は、最初の画像で止める
        if(isStopped) time = 0;

        Effect effect = effects[shown];

        float start = wait + (effect.mark != null ? markTime : 0);
        float coverStart = start + effect.duaration + effect.hold;

        time += Time.unscaledDeltaTime;
        if(time > coverStart + coverTime) time = 0;

        float progress = Mathf.Clamp01((time - start) / effect.duaration);
        float coverAlpha = Mathf.Clamp01((time - coverStart) / coverTime);
        
        if (effect.mark != null) UpdateMark(effect.mark, time - wait);

        // 終わるまでは during、終わったら after を後ろに出す
        bool isFinished = progress >= 1f;
        back.texture = effect.during != null && !isFinished
                       ? effect.during
                       : effect.after;

        if (material != null)
        {
            material.SetFloat(ProgressID, progress);
        }
        else
        {
            front.color = new Color(1, 1, 1,
                          1 - Mathf.SmoothStep(0, 1, progress));
        }

        cover.color = new Color(1, 1, 1, coverAlpha);
    }

    // index 番目の演出に切り替えて、最初から再生する
    public void Show(int index)
    {
        shown = index;
        time = 0;

        foreach (Effect e in effects)
        {
            if (e.mark != null) e.mark.gameObject.SetActive(false);
        }

        Effect effect = effects[index];
        front.texture = effect.before;
        cover.texture = effect.before;

        // 演出をかける範囲に、Front の大きさを合わせる
        Rect area = effect.rect;
        front.rectTransform.anchorMin = area.min;
        front.rectTransform.anchorMax = area.max;
        front.color = Color.white;

        if (material != null) Destroy(material);
        material = effect.material != null 
                   ? new Material(effect.material)
                   : null;

        front.material = material;

        if(material == null) return;

        material.SetVector(SrcRectID, new Vector4(area.x,area.y, 
                                     area.width, area.height));
        material.SetVector(ImpactID, new Vector2(0.42f, 0.32f));
        material.SetVector(GravityID, Vector2.down);
    }

    public void SetStopped(bool stopped)
    {
        isStopped = stopped;
    }

    // 「！」を出す（大きさ 0 → 1.2 → 1）。t は出し始めてからの秒数
    void UpdateMark(RectTransform mark, float t)
    {
        mark.gameObject.SetActive(t >= 0 && t < markTime);

        float p = Mathf.Clamp01(t / 0.2f);
        float scale = p < 0.6f
             ? Mathf.Lerp(0f, 1.2f, p / 0.6f)
             : Mathf.Lerp(1.2f, 1f, (p - 0.6f) / 0.4f);

        mark.localScale = Vector3.one * scale;
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
