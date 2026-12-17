using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;

public class PausePresenter : MonoBehaviour
{
    [SerializeField] PauseView view;
    [SerializeField] SettingsController settings;
    [SerializeField] DemoNavigator navigator;     // ハブに戻るときに使う
    [SerializeField] ScreenTransition transition;
    [SerializeField] InputProvider input;

    [Header("ポーズできるか調べる画面")]
    [SerializeField] GameObject gameplayScreen;

    bool isOpen;
    bool isPlaying;   // 開く・閉じる演出の途中か

    void Start()
    {
        view.HideNow();

        view.Resumed.Subscribe(_ => Close().Forget()).AddTo(this);
        view.SettingsSelected.Subscribe(_ => settings.Open()).AddTo(this);
        view.TitleSelected.Subscribe(_ => BackToTitle().Forget()).AddTo(this);

        // 設定が開いた・閉じたら、ポーズメニューに伝える
        settings.IsOpen
            .Skip(1)
            .Subscribe(isSettingsOpen => view.SetSettingsOpen(isSettingsOpen)).AddTo(this);

        // Esc: ゲーム画面が出ているときだけ受ける
        input.BackPressed
            .Where(_ => gameplayScreen.activeInHierarchy)
            .Subscribe(_ => OpenOrClose()).AddTo(this);
    }

    // 開いていれば閉じる。閉じていれば開く
    void OpenOrClose()
    {
        if (transition.IsPlaying) return;
        if (settings.IsOpen.CurrentValue) return;

        if (isOpen)
        {
            Close().Forget();
        } 
        else
        {
            Open().Forget();
        } 
    }

    async UniTask Open()
    {
        if (isOpen || isPlaying) return;

        isOpen = true;
        isPlaying = true;
        Time.timeScale = 0f;   // 時間を止める

        await view.Show();

        isPlaying = false;
    }

    async UniTask Close()
    {
        if (!isOpen || isPlaying) return;

        isPlaying = true;

        await view.Hide();

        Time.timeScale = 1f;   // 時間を動かす
        isOpen = false;
        isPlaying = false;
    }

    async UniTask BackToTitle()
    {
        if (!isOpen || isPlaying) return;

        await Close();
        navigator.BackToMenu();
    }

    void OnDisable()
    {
        // 途中で消えても、時間が止まったままにならないように戻す
        Time.timeScale = 1f;
    }
}
