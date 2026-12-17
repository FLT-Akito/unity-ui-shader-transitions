using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PauseView : MonoBehaviour
{
    [SerializeField] Image dim;                  
    [SerializeField] RectTransform panel;        
    [SerializeField] CanvasGroup panelGroup;     
    [SerializeField] Button resumeButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button titleButton;
    [SerializeField] float duration = 0.6f;      

    static readonly int BlurAmountId = Shader.PropertyToID("_BlurAmount");

    public Observable<Unit> Resumed => resumeButton.OnClickAsObservable();
    public Observable<Unit> SettingsSelected => settingsButton.OnClickAsObservable();
    public Observable<Unit> TitleSelected => titleButton.OnClickAsObservable();

    public void HideNow()
    {
        Apply(0f);
        gameObject.SetActive(false);
    }

    // 背景をぼかしながら、パネルを出す
    public async UniTask Show()
    {
        gameObject.SetActive(true);
        panelGroup.interactable = true;

        await Play(0f, 1f);
    }

    // ぼけを戻しながら、パネルを隠す
    public async UniTask Hide()
    {
        // 閉じている途中のボタンを操作できなくして、選択も外す
        panelGroup.interactable = false;
        EventSystem.current.SetSelectedGameObject(null);

        await Play(1f, 0f);

        gameObject.SetActive(false);
    }

    // 設定が出ている間は、ポーズメニューを操作できなくする
    public void SetSettingsOpen(bool isOpen)
    {
        panelGroup.interactable = !isOpen;

        // 設定が閉じたら、「設定」を選んだ状態に戻す
        if (!isOpen) settingsButton.Select();
    }

    async UniTask Play(float from, float to)
    {
        // timeScale = 0 でも進むように、unscaledDeltaTime を使う
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            float value = Mathf.Lerp(from, to, time / duration);
            Apply(Mathf.SmoothStep(0f, 1f, value));
            await UniTask.Yield();
        }

        Apply(to);
    }

    void Apply(float amount)
    {
        Shader.SetGlobalFloat(BlurAmountId, amount);
        dim.color = new Color(0f, 0f, 0f, 0.15f * amount);
        panel.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, amount);
        panelGroup.alpha = amount;
    }

    void OnDisable()
    {
        // 途中で消えても、ぼけが残らないように戻す
        Shader.SetGlobalFloat(BlurAmountId, 0f);
    }
}
