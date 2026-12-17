using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class EncounterView : MonoBehaviour
{
    [Header("画面")]
    [SerializeField] GameObject fieldScreen;
    [SerializeField] GameObject battleScreen;

    [Header("遭遇")]
    [SerializeField] RectTransform encounterMark;
    [SerializeField] RectTransform pilot;

    [Header("戦闘画面")]
    [SerializeField] RectTransform battleZoomRoot;
    [SerializeField] Image battleShade;

    [Header("動いたまま割る")]
    [SerializeField] Canvas fieldCanvas;
    [SerializeField] Camera fieldCamera;

    RenderTexture fieldTexture;
    Camera mainCamera;

    public bool IsFieldShown => fieldScreen.activeInHierarchy;
    public bool IsBattleShown => battleScreen.activeInHierarchy;

    void Start()
    {
        encounterMark.gameObject.SetActive(false);
        mainCamera = fieldCanvas.worldCamera;
        fieldCamera.enabled = false;
    }

    // 「！」を弾ませながら表示する（大きさ 0 → 1.2 → 1）
    public async UniTask ShowMarkAsync()
    {
        const float length = 0.2f;

        encounterMark.localScale = Vector3.one;
        encounterMark.gameObject.SetActive(true);

        float time = 0;
        while(time < length)
        {
            float t = time / length;
            float scale = t < 0.6f
                 ? Mathf.Lerp(0f, 1.2f, t / 0.6f)
                 : Mathf.Lerp(1.2f, 1f, (t - 0.6f) / 0.4f);

            encounterMark.localScale = Vector3.one * scale;
            time += Time.unscaledDeltaTime;
            await UniTask.Yield();     
        }

        encounterMark.localScale = Vector3.one;
    }

    // フィールド画面 → 戦闘画面
    public void SwitchToBattle()
    {
        encounterMark.gameObject.SetActive(false);

        fieldCanvas.worldCamera = fieldCamera;
        fieldCamera.enabled = true;

        battleScreen.SetActive(true);
    }

    // Pilot の位置を、撮った絵の uv（0〜1）に直す
    public Vector2 GetImpactUV()
    {
        Camera cam = pilot.GetComponentInParent<Canvas>().worldCamera;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam,
                                                      pilot.position);


        float x = screen.x / Screen.width;
        float y = screen.y / Screen.height;

        return new Vector2(x, y);
    }

    // 破片の動きに合わせて、BattleScreen を「拡大・暗い」→「元の大きさ・明るい」に戻す
    public void UpdateBattleScreen(float t)
    {
        // シェーダーの breakProgress と同じ計算（t = 0.38 で 0、t = 1 で 1）
        float breakProgress = Mathf.Clamp01((t - 0.38f) / 0.62f);

        // 動き始めと終わりをゆっくりにする
        float eased = Mathf.SmoothStep(0f, 1f, breakProgress);

        // 大きさ: 1.15倍 → 1倍
        battleZoomRoot.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, eased);

        // 暗さ: BattleShade の透明度 0.65 → 0
        Color shade = battleShade.color;
        shade.a = Mathf.Lerp(0.65f, 0f, eased);
        battleShade.color = shade;
    }

    // FieldCamera が描く先を、画面と同じ大きさで用意して返す
    public RenderTexture PrepareFieldTexture()
    {
        if (fieldTexture == null || fieldTexture.width != Screen.width ||
         fieldTexture.height != Screen.height)
        {
            if(fieldTexture != null) fieldTexture.Release();
            fieldTexture = new RenderTexture(Screen.width,Screen.height,24);
        }

        fieldCamera.targetTexture = fieldTexture;
        return fieldTexture;
    }

    // 割れ終わったら、FieldCanvas を Main Camera に戻して FieldScreen を隠す
    public void RestoreField()
    {
        fieldCamera.enabled = false;
        fieldCanvas.worldCamera = mainCamera;
        fieldScreen.SetActive(false);
    }

    void OnDestroy()
    {
        if (fieldTexture != null) fieldTexture.Release();
    }
}
