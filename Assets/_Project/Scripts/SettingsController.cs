using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class SettingsController : MonoBehaviour
{
    [SerializeField] Button openButton;          // メニューの BlurButton
    [SerializeField] Button closeButton;         // パネルの CloseButton
    [SerializeField] RectTransform panel;        // SettingsPanel
    [SerializeField] Image dim;                  // Dim
    [SerializeField] float duration = 0.4f;      // 演出の時間（秒）
    [SerializeField] float openX = -40f;         // 開いたときのパネルの位置
    [SerializeField] float closedX = 520f;       // 閉じたときのパネルの位置（画面の外）

    static readonly int BlurAmountId = Shader.PropertyToID("_BlurAmount");

    bool isPlaying;

    void Start()
    {
        Apply(0f);
        dim.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);

        openButton.onClick.AddListener(() => Play(0f, 1f).Forget());
        closeButton.onClick.AddListener(() => Play(1f, 0f).Forget());
    }

    async UniTask Play(float from, float to)
    {
        if(isPlaying) return;
        isPlaying = true;

        dim.gameObject.SetActive(true);
        panel.gameObject.SetActive(true);

        for(float time = 0; time < duration; time += Time.deltaTime)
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
        }
        isPlaying = false;
    }

    // amount：0 = 閉じた状態、1 = 開いた状態
    void Apply(float amount)
    {
        Shader.SetGlobalFloat(BlurAmountId,amount);
        dim.color = new Color(0f,0f,0f,0.35f * amount);
        panel.anchoredPosition = new Vector2(Mathf.Lerp(closedX, openX, amount),0);
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat(BlurAmountId,0f);
    }
}
