using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// スライダーが選ばれている間、行の枠を光らせる
public class SliderRow : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
{
    [SerializeField] Slider slider;
    [SerializeField] Image frame;       // 行を囲む細い枠
    [SerializeField] GameObject glow;   // 枠の外側の光

    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color selectedColor = new Color32(242, 166, 35, 255);

    const float startExtra = 36f;    // 選んだ瞬間に、枠を大きくする量
    const float shrinkTime = 0.15f;  // 元の大きさに縮むまでの秒数

    bool isSelected;
    float time;   // 選ばれてからの秒数

    void OnEnable()
    {
        Show(false);
    }

    void Update()
    {
        bool now = EventSystem.current.currentSelectedGameObject == slider.gameObject;
        if (now != isSelected) Show(now);

        if (isSelected) Shrink();
    }

    // マウスが行に乗ったとき
    public void OnPointerEnter(PointerEventData eventData)
    {
        slider.Select();
    }

    // 行の中の、スライダー以外の所を押したとき
    public void OnPointerDown(PointerEventData eventData)
    {
        slider.Select();
    }

    void Show(bool selected)
    {
        isSelected = selected;
        time = 0f;

        frame.color = selected ? selectedColor : normalColor;
        frame.rectTransform.sizeDelta = Vector2.zero;
        glow.SetActive(selected);
    }

    // 大きくした枠を、元の大きさまで縮める
    void Shrink()
    {
        float t = Mathf.Clamp01(time / shrinkTime);
        float extra = Mathf.Lerp(startExtra, 0f, Mathf.SmoothStep(0f, 1f, t));
        frame.rectTransform.sizeDelta = new Vector2(extra, extra);

        time += Time.unscaledDeltaTime;
    }
}
