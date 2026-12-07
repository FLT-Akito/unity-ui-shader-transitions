using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseController : MonoBehaviour
{
    [Header("ゲーム画面")]
    [SerializeField] GameObject gameplayScreen;   
    [SerializeField] Button pauseButton;          // GameplayScreen/PauseButton

    [Header("ポーズメニュー")]
    [SerializeField] GameObject pauseRoot;        
    [SerializeField] Image dim;                   // PauseRoot/Dim
    [SerializeField] RectTransform panel;         
    [SerializeField] CanvasGroup panelGroup;      // PausePanel の Canvas Group
    [SerializeField] Button resumeButton;         
    [SerializeField] Button titleButton;          

    [Header("設定パネル")]
    [SerializeField] GameObject settingsPanel;

    [Header("終了確認ダイアログ")]
    [SerializeField] GameObject quitDialogRoot;

    [Header("演出")]
    [SerializeField] float duration = 0.6f;       

    [Header("タイトルに戻るときに呼ぶ処理")]
    [SerializeField] UnityEvent onBackToTitle;

    static readonly int BlurAmountId = Shader.PropertyToID("_BlurAmount");

    bool isOpen;
    bool isPlaying;

    void Start()
    {
        Apply(0f);
        pauseRoot.SetActive(false);

        pauseButton.onClick.AddListener(() => Open().Forget());
        resumeButton.onClick.AddListener(() => Close().Forget());
        titleButton.onClick.AddListener(() => BackToTitle().Forget());
    }

    void Update()
    {
        if(Keyboard.current == null) return;

        if(!Keyboard.current.escapeKey.wasPressedThisFrame) return;

        // ゲーム画面が出ていないときはポーズしない
        if (!gameplayScreen.activeInHierarchy) return;

        if(settingsPanel.activeSelf) return;
        if (quitDialogRoot.activeSelf) return;
        
        if (isOpen)
        {
            Close().Forget();
        }
        else
        {
            Open().Forget();
        }
    }

    // ポーズを開く
    async UniTask Open()
    {
        if(isOpen || isPlaying) return;
        isOpen = true;

        Time.timeScale = 0f;  //時間を止める
        pauseRoot.SetActive(true);

        await Play(0f, 1f);

        // 「ゲームに戻る」を選択中にする（キーボードやパッドで操作できるように）
       EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    // ポーズを閉じる
    async UniTask Close()
    {
        if (!isOpen || isPlaying) return;

        EventSystem.current.SetSelectedGameObject(null);

        await Play(1f, 0f);

        pauseRoot.SetActive(false);
        Time.timeScale = 1f;
        isOpen = false;
    }

    // 閉じてから、タイトルに戻る
    async UniTask BackToTitle()
    {
        if (!isOpen || isPlaying) return;

        await Close();
        onBackToTitle.Invoke();
    }

    // amount を from → to に、duration 秒かけて進める
    async UniTask Play(float from, float to)
    {
        isPlaying = true;

        // timeScale = 0 でも進むように、unscaledDeltaTime を使う
        for(float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            float progress = time / duration;
            float value = Mathf.Lerp(from, to, progress);
            Apply(Mathf.SmoothStep(0f, 1f, value));
            await UniTask.Yield();
        }

        Apply(to);
        isPlaying = false;
    }

    void Apply(float amount)
    {
        Shader.SetGlobalFloat(BlurAmountId, amount);
        dim.color = new Color(0f, 0f, 0f, 0.4f * amount);
        panel.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, amount);
        panelGroup.alpha = amount;
    }

    void OnDisable()
    {
        // 途中で消えても、ブラーと時間が残らないように戻す
        Shader.SetGlobalFloat(BlurAmountId, 0f);
        Time.timeScale = 1f;
    }
}
