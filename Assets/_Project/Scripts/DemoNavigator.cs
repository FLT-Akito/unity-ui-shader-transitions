using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DemoNavigator : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;

    [Header("画面")]
    [SerializeField] GameObject menuScreen;       // ハブ
    [SerializeField] GameObject inventoryScreen;  // 1. ディゾルブ
    [SerializeField] GameObject fieldScreen;      // 2. ガラス割れ（割る前）
    [SerializeField] GameObject battleScreen;     // 2. ガラス割れ（割った後）
    [SerializeField] GameObject gameplayScreen;   // 3. ブラー / 4. 電源オフ

    [Header("ハブのボタン")]
    [SerializeField] Button dissolveButton;
    [SerializeField] Button glassButton;
    [SerializeField] Button blurButton;
    [SerializeField] Button powerOffButton;

    [Header("戻るボタン")]
    [SerializeField] Button inventoryBackButton;
    [SerializeField] Button fieldBackButton;
    [SerializeField] Button battleBackButton;
    [SerializeField] Button gameplayBackButton;

    [Header("演出")]
    [SerializeField] Material dissolveMaterial;
    [SerializeField] float duration = 1.2f;

    [Header("電源オフのデモ")]
    [SerializeField] QuitController quitController;

    
    void Start()
    {
        // 最初はハブだけを表示する
        ShowOnly(menuScreen);

        // ハブ → 各デモ
        dissolveButton.onClick.AddListener(() => GoTo(inventoryScreen));
        glassButton.onClick.AddListener(() => GoTo(fieldScreen));
        blurButton.onClick.AddListener(() => GoTo(gameplayScreen));
        powerOffButton.onClick.AddListener(GoToPowerOff);

        // 各デモ → ハブ
        inventoryBackButton.onClick.AddListener(BackToMenu);
        fieldBackButton.onClick.AddListener(BackToMenu);
        battleBackButton.onClick.AddListener(BackToMenu);
        gameplayBackButton.onClick.AddListener(BackToMenu);
    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current == null) return;

        // ハブが出ているときだけ、数字キーで移動する
        if (!menuScreen.activeSelf) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) GoTo(inventoryScreen);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame) GoTo(fieldScreen);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame) GoTo(gameplayScreen);
        else if (Keyboard.current.digit4Key.wasPressedThisFrame) GoToPowerOff();
    }

    public void BackToMenu()
    {
        GoTo(menuScreen);
    }

    // 画面全体ディゾルブで、to の画面に切り替える
    void GoTo(GameObject to)
    {
        transition.Play(dissolveMaterial, duration, () => ShowOnly(to)).Forget();
    }

    // 電源オフのデモへ: GameplayScreen に切り替えて、終了確認ダイアログを開いた状態にする
    void GoToPowerOff()
    {
        transition.Play(dissolveMaterial, duration, () =>
        {
            ShowOnly(gameplayScreen);
            quitController.OpenDialog();
        }).Forget();
    }

    // target だけを表示して、ほかの画面は全部隠す
    void ShowOnly(GameObject target)
    {
        menuScreen.SetActive(false);
        inventoryScreen.SetActive(false);
        fieldScreen.SetActive(false);
        battleScreen.SetActive(false);
        gameplayScreen.SetActive(false);

        target.SetActive(true);
    }
}
