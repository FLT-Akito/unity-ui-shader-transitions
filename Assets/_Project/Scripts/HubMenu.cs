using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class HubMenu : MonoBehaviour
{
    [SerializeField] Button[] buttons;         
    [SerializeField] RectTransform cursor;        // 黄色い帯
    [SerializeField] float cursorSpeed = 1200f;   // 帯の速さ（1秒に動く距離）
    [SerializeField] Color normalColor = new Color32(231, 229, 223, 255);
    [SerializeField] Color selectedColor = new Color32(20, 22, 29, 255);

    [Header("文字のずれ")]
    [SerializeField] Color normalRed = new Color32(255, 60, 60, 128);
    [SerializeField] Color normalCyan = new Color32(60, 220, 255, 128);
    [SerializeField] Color selectedRed = new Color32(200, 30, 30, 150);
    [SerializeField] Color selectedCyan = new Color32(0, 140, 160, 150);

    [Header("終了確認")]
    [SerializeField] QuitController quitController;

    const float restSplit = 2f;     // 普段のずれ
    const float stepTime = 0.04f;   // 1コマの長さ（秒）

    // 選んだ瞬間の動き（1コマずつ）
    static readonly float[] slideSteps = { -7f, -3f, 1f, 4f, 2f, 0f };
    static readonly float[] splitSteps = { 12f, 6f, -2f, -7f, -3f, restSplit };

    TMP_Text[] reds;     // 赤い文字（4つ）
    TMP_Text[] cyans;    // 水色の文字（4つ）
    float splitTime;     // 選んでからの秒数

    TMP_Text[] labels;
    GameObject[] frames;
    Camera uiCamera;
   
    int current;   
    public int Current => current;
    public bool IsStopped => quitController.IsOpen;   // 終了確認が出ている間は止める

    string[] texts;

    void Awake()
    {
        uiCamera = GetComponentInParent<Canvas>().worldCamera;

        labels = new TMP_Text[buttons.Length];
        frames = new GameObject[buttons.Length];
        texts = new string[buttons.Length];
        reds = new TMP_Text[buttons.Length];    
        cyans = new TMP_Text[buttons.Length];   

        for (int i = 0; i < buttons.Length; i++)
        {
            labels[i] = buttons[i].GetComponentInChildren<TMP_Text>();
            frames[i] = buttons[i].transform.Find("Frame").gameObject;
            texts[i] = labels[i].text;

            reds[i] = CopyLabel(labels[i]);  
            cyans[i] = CopyLabel(labels[i]);
        }

        Show(0);
    }

    // label を複製して、すぐ後ろに置く
    TMP_Text CopyLabel(TMP_Text label)
    {
        TMP_Text copy = Instantiate(label, label.transform.parent);
        copy.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
        copy.text = label.text.Replace("<alpha=#73>", "<alpha=#00>");
        return copy;
    }

    void Update()
    {
        if (!IsStopped)
        {
            SelectByMouse();
            FollowSelection();
        }

        MoveCursor();
        PlaySplit();
    }

    void SelectByMouse()
    {
        if(Mouse.current == null) return;
        if(Mouse.current.delta.ReadValue() == Vector2.zero) return;

        Vector2 mouse = Mouse.current.position.ReadValue();

        foreach(Button button in buttons)
        {
            RectTransform rect = (RectTransform)button.transform;

            if(RectTransformUtility.RectangleContainsScreenPoint(rect, 
               mouse,uiCamera))
            {
                button.Select();
            }
        }
    }

    void FollowSelection()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject != selected) continue;

            if (i != current) Show(i);
            return;
        }

        buttons[current].Select();
    }

    public void Show(int index)
    {
        current = index;
        splitTime = 0;

        for (int i = 0; i < buttons.Length; i++)
        {
            bool isSelected = i == current;
            labels[i].color = isSelected ? selectedColor : normalColor;

            labels[i].text = isSelected
               ? texts[i].Replace("<alpha=#73>", "<alpha=#F2>")
               : texts[i];

            frames[i].SetActive(!isSelected);

            reds[i].color = isSelected ? selectedRed : normalRed;
            cyans[i].color = isSelected ? selectedCyan : normalCyan;
            PlaceLabel(i, 0, restSplit);
        }
    }

    void MoveCursor()
    {
        Vector3 target = cursor.parent.InverseTransformPoint(
                                buttons[current].transform.position);

        Vector3 position = cursor.localPosition;
        position.y = Mathf.MoveTowards(position.y, target.y,
                                 cursorSpeed * Time.unscaledDeltaTime);

        cursor.localPosition = position;
    }

    // 選んだ項目の文字を、コマ送りでずらす
    void PlaySplit()
    {
        splitTime += Time.unscaledDeltaTime;

        int step = Mathf.Min((int)(splitTime / stepTime), slideSteps.Length - 1);
        PlaceLabel(current, slideSteps[step], splitSteps[step]);
    }

    // slide: 文字全体のずれ、split: 赤と水色が左右に離れる幅
    void PlaceLabel(int i, float slide, float split)
    {
        labels[i].rectTransform.anchoredPosition = new Vector2(slide, 0);
        reds[i].rectTransform.anchoredPosition = new Vector2(slide - split, 0);
        cyans[i].rectTransform.anchoredPosition = new Vector2(slide + split, 0);
    }
}
