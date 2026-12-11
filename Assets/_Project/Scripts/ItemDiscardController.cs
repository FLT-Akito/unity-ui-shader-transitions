using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class ItemDiscardController : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;

    [Header("アイテム")]
    [SerializeField] RectTransform itemCard;
    [SerializeField] GameObject emptyLabel;

    [Header("ボタン")]
    [SerializeField] Button discardButton;
    [SerializeField] Button restockButton;
    [SerializeField] Button backButton;

    [Header("演出")]
    [SerializeField] RawImage partialOverlay;
    [SerializeField] Material dissolveMaterial;
    [SerializeField] float duration = 1.6f;

    static readonly int ProgressID = Shader.PropertyToID("_Progress");
    static readonly int SrcRectID = Shader.PropertyToID("_SrcRect");

    bool isPlaying;

    void Start()
    {
        partialOverlay.gameObject.SetActive(false);
        Restock();
        
        discardButton.onClick.AddListener(() => DiscardAsync().Forget());
        restockButton.onClick.AddListener(Restock);
    }

    // アイテムを元に戻す
    void Restock()
    {
        itemCard.gameObject.SetActive(true);
        emptyLabel.SetActive(false);
        restockButton.gameObject.SetActive(false);
    }

    // アイテムを捨てる
    async UniTask DiscardAsync()
    {
        if (isPlaying) return;
        isPlaying = true;
        backButton.interactable = false;

        //今の画面をキャプチャする
        RenderTexture captured = await transition.CaptureAsync();

        //ItemCard が画面のどこにあるかを調べる
        Rect cardRect = GetScreenRect(itemCard);

        //PartialOverlay に撮った絵を入れて、ItemCard と同じ場所に重ねる
        Material instance = new Material(dissolveMaterial);
        instance.SetFloat(ProgressID,0);
        instance.SetVector(SrcRectID, ToSrcRect(cardRect));

        partialOverlay.texture = captured;
        partialOverlay.material = instance;
        partialOverlay.gameObject.SetActive(true);
        PlaceOverlay(cardRect);

        itemCard.gameObject.SetActive(false);

        //_Progress を 0 → 1 に進める 
        float time = 0;
        while(time < duration)
        {
            instance.SetFloat(ProgressID, time / duration);
            time += Time.unscaledDeltaTime;
            await UniTask.Yield();
        }

        partialOverlay.gameObject.SetActive(false);
        partialOverlay.texture = null;
        partialOverlay.material = null;
        Destroy(instance);

        emptyLabel.SetActive(true);
        restockButton.gameObject.SetActive(true);
        backButton.interactable = true;
        isPlaying = false;
    }

    // UI が画面のどこにあるかを、ピクセル単位の四角形で返す
    Rect GetScreenRect(RectTransform target)
    {
        Camera cam = target.GetComponentInParent<Canvas>().worldCamera;

        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners); //左下から時計回りに角のワールド座標を取得

        //左下
        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam,corners[0]);

        // 右上
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam,corners[2]);
        return new Rect(min, max - min);
    }

    // ピクセル単位の四角形を、_SrcRect 用の 0〜1 の値に直す
    Vector4 ToSrcRect(Rect rect)
    {
        float x = rect.x / Screen.width;
        float y = rect.y / Screen.height;
        float w = rect.width / Screen.width;
        float h = rect.height / Screen.height;

        // DirectX などでは撮った絵が上下逆なので、上下反転して読む
        return SystemInfo.graphicsUVStartsAtTop
               ? new Vector4(x, 1.0f - y, w, -h)
               : new Vector4(x, y, w, h);
    }

    // PartialOverlay を、指定した四角形の位置と大きさに合わせる
    void PlaceOverlay(Rect rect)
    {
        RectTransform rt = partialOverlay.rectTransform;
        rt.position = rect.center;
        rt.sizeDelta = rect.size / partialOverlay.canvas.scaleFactor;
    }
}
