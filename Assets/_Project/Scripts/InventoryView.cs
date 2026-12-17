using Cysharp.Threading.Tasks;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryView : MonoBehaviour
{
    [Header("アイテム")]
    [SerializeField] RectTransform itemCard;
    [SerializeField] GameObject emptyLabel;

    [Header("操作")]
    [SerializeField] Button discardButton;
    [SerializeField] TMP_Text actionLabel;   

    [Header("演出")]
    [SerializeField] RawImage partialOverlay;
    [SerializeField] Material dissolveMaterial;
    [SerializeField] float duration = 1.6f;

    static readonly int ProgressID = Shader.PropertyToID("_Progress");
    static readonly int SrcRectID = Shader.PropertyToID("_SrcRect");

    readonly Subject<Unit> spacePressed = new();
    readonly Subject<Unit> escPressed = new();

    public Observable<Unit> DiscardClicked => discardButton.OnClickAsObservable();
    public Observable<Unit> SpacePressed => spacePressed;
    public Observable<Unit> EscPressed => escPressed;

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame) spacePressed.OnNext(Unit.Default);
        else if (Keyboard.current.escapeKey.wasPressedThisFrame) escPressed.OnNext(Unit.Default);
    }

    public void ShowItem(bool hasItem)
    {
        itemCard.gameObject.SetActive(hasItem);
        emptyLabel.SetActive(!hasItem);
        actionLabel.text = hasItem ? "捨てる" : "もう一度";
    }

    // captured（今の画面を撮った絵）を使って、カードだけを溶かす
    public async UniTask PlayDissolve(Texture captured)
    {
        // ItemCard が画面のどこにあるかを調べる
        Rect cardRect = GetScreenRect(itemCard);

        // PartialOverlay に撮った絵を入れて、ItemCard と同じ場所に重ねる
        Material instance = new Material(dissolveMaterial);
        instance.SetFloat(ProgressID, 0);
        instance.SetVector(SrcRectID, ToSrcRect(cardRect));

        partialOverlay.texture = captured;
        partialOverlay.material = instance;
        partialOverlay.gameObject.SetActive(true);
        PlaceOverlay(cardRect);

        itemCard.gameObject.SetActive(false);

        for (float time = 0; time < duration; time += Time.unscaledDeltaTime)
        {
            instance.SetFloat(ProgressID, time / duration);
            await UniTask.Yield();
        }

        partialOverlay.gameObject.SetActive(false);
        partialOverlay.texture = null;
        partialOverlay.material = null;
        Destroy(instance);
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

        return SystemInfo.graphicsUVStartsAtTop
               ? new Vector4(x, 1.0f - y, w, -h)
               : new Vector4(x, y, w, h);
    }

    void PlaceOverlay(Rect rect)
    {
        RectTransform rt = partialOverlay.rectTransform;
        rt.position = rect.center;
        rt.sizeDelta = rect.size / partialOverlay.canvas.scaleFactor;
    }
}
