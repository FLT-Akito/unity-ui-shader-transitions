using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SettingsController : MonoBehaviour
{
    [SerializeField] Button openButton;          // ポーズメニューの SettingsButton
    [SerializeField] Button closeButton;         // パネルの CloseButton
    [SerializeField] RectTransform panel;        // SettingsPanel
    [SerializeField] Image dim;                  // Dim
    [SerializeField] float duration = 0.4f;      // 演出の時間（秒）
    [SerializeField] float openX = -40f;         // 開いたときのパネルの位置
    [SerializeField] float closedX = 520f;       // 閉じたときのパネルの位置（画面の外）

    [Header("キー操作")]
    [SerializeField] CanvasGroup pauseGroup;     // PausePanel の Canvas Group

    bool isPlaying;

    void Start()
    {
        Apply(0f);
        dim.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);

        openButton.onClick.AddListener(() => Play(0f, 1f).Forget());
        closeButton.onClick.AddListener(() => Play(1f, 0f).Forget());
    }

    void Update()
    {
        if (Keyboard.current == null) return;
        if (!panel.gameObject.activeSelf) return;

        // パネルが出ているときは、Esc でも閉じる
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Play(1f, 0f).Forget();
        }
    }

    async UniTask Play(float from, float to)
    {
        if(isPlaying) return;
        isPlaying = true;

        // 後ろのポーズメニューを操作できなくして、選択も外す
        pauseGroup.interactable = false;
        EventSystem.current.SetSelectedGameObject(null);

        dim.gameObject.SetActive(true);
        panel.gameObject.SetActive(true);

        for(float time = 0; time < duration; time += Time.unscaledDeltaTime)
        {
            float progress = time / duration;
            float value = Mathf.Lerp(from, to, progress);
            Apply(Mathf.SmoothStep(0f,1f,value));
            await UniTask.Yield();
        }

        Apply(to);

        if(to == 0f)
        {
            dim.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);

            // ポーズメニューを操作できるように戻して、「設定」を選ぶ
            pauseGroup.interactable = true;
            openButton.Select();
        }

        isPlaying = false;
    }

    // amount：0 = 閉じた状態、1 = 開いた状態
    void Apply(float amount)
    {
        dim.color = new Color(0f,0f,0f,0.35f * amount);
        panel.anchoredPosition = new Vector2(Mathf.Lerp(closedX, openX, amount),0);
    }
}
