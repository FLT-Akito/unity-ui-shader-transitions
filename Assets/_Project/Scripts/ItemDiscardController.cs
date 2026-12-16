using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ItemDiscardController : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;
    [SerializeField] DemoNavigator navigator;      // ハブに戻るときに使う
    [SerializeField] GameObject inventoryScreen;

    [Header("アイテム")]
    [SerializeField] RectTransform itemCard;
    [SerializeField] GameObject emptyLabel;

    [Header("操作")]
    [SerializeField] Button discardButton;
    [SerializeField] TMP_Text actionLabel;   // スペースの説明の文字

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
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        if (!inventoryScreen.activeInHierarchy) return;

        // 演出やフェードの途中は、キーを受け付けない
        if (isPlaying || transition.IsPlaying) return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            // アイテムがあれば捨てる。なければ元に戻す
            if (itemCard.gameObject.activeSelf) DiscardAsync().Forget();
            else Restock();
        }
        else if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            navigator.BackToMenu();
        }
    }

    // アイテムを元に戻す
    void Restock()
    {
        itemCard.gameObject.SetActive(true);
        emptyLabel.SetActive(false);
        actionLabel.text = "捨てる";
    }

    // アイテムを捨てる
    async UniTask DiscardAsync()
    {
        if (isPlaying || transition.IsPlaying) return;
        isPlaying = true;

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
        actionLabel.text = "もう一度";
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
