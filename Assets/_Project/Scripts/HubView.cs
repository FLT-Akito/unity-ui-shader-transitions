using R3;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HubView : MonoBehaviour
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

    [Header("キーの説明")]                 
    [SerializeField] GameObject keyHints;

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
   
    int shown;         //今、黄色く見せている番号
    bool isStopped;    //操作を受け付けないか

    readonly Subject<int> selected = new();
    readonly Subject<int> submitted = new();
    public Observable<int> Selected => selected;
    public Observable<int> Submitted => submitted;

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

            int index = i;
            buttons[i].OnClickAsObservable()
                .Subscribe(_=> submitted.OnNext(index)).AddTo(this);
        }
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
        if (!isStopped)
        {
            SelectByMouse();
            FollowSelection();
            SubmitByNumber();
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
        GameObject target = EventSystem.current.currentSelectedGameObject;

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject != target) continue;

            if (i != shown) selected.OnNext(i);
            return;
        }

        buttons[shown].Select();
    }

    void SubmitByNumber()
    {
        if (Keyboard.current == null) return;

        for(int i = 0; i < buttons.Length; i++)
        {
            if (!Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) continue;
            
            buttons[i].Select();
            submitted.OnNext(i);
            return;
        }
    }

    public void SetStopped(bool stopped)
    {
        isStopped = stopped;
        keyHints.SetActive(!stopped);
    }

    public void Show(int index)
    {
        shown = index;
        splitTime = 0;

        for (int i = 0; i < buttons.Length; i++)
        {
            bool isSelected = i == shown;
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
                                buttons[shown].transform.position);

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
        PlaceLabel(shown, slideSteps[step], splitSteps[step]);
    }

    // slide: 文字全体のずれ、split: 赤と水色が左右に離れる幅
    void PlaceLabel(int i, float slide, float split)
    {
        labels[i].rectTransform.anchoredPosition = new Vector2(slide, 0);
        reds[i].rectTransform.anchoredPosition = new Vector2(slide - split, 0);
        cyans[i].rectTransform.anchoredPosition = new Vector2(slide + split, 0);
    }
}
