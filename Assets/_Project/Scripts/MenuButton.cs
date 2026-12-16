using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButton : MonoBehaviour,
 ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField] Button button;
    [SerializeField] Image background;    // ボタン自身の Image
    [SerializeField] GameObject frame;    // 細い枠
    [SerializeField] TMP_Text label;

    [SerializeField] Color normalBack = new Color32(15, 20, 31, 0);
    [SerializeField] Color selectedBack = new Color32(242, 166, 35, 240);
    [SerializeField] Color normalText = new Color32(231, 229, 223, 255);
    [SerializeField] Color selectedText = new Color32(20, 22, 29, 255);

    void OnEnable()
    {
        Show(false);
    }

    // 選ばれたとき
    public void OnSelect(BaseEventData eventData)
    {
        Show(true);
    }

    // 選択が外れたとき
    public void OnDeselect(BaseEventData eventData)
    {
        Show(false);
    }

    // マウスが乗ったとき
    public void OnPointerEnter(PointerEventData eventData)
    {
        button.Select();
    }

    void Show(bool isSelected)
    {
        background.color = isSelected ? selectedBack : normalBack;
        label.color = isSelected ? selectedText : normalText;
        frame.SetActive(!isSelected);
    }

}
