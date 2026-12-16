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
    [SerializeField] GameObject gameplayScreen;   // 3. ブラー

    [Header("ハブのボタン")]
    [SerializeField] Button dissolveButton;
    [SerializeField] Button glassButton;
    [SerializeField] Button blurButton;
    [SerializeField] Button powerOffButton;

    [Header("演出")]
    [SerializeField] float fadeDuration = 0.8f;   // 黒くなる＋戻る の合計（秒）

    [Header("電源オフのデモ")]
    [SerializeField] QuitController quitController;
    [SerializeField] HubMenu hubMenu;

    const int powerOffIndex = 3;   // ハブの項目の番号（上から 0, 1, 2, 3）

    
    void Start()
    {
        // 最初はハブだけを表示する
        ShowOnly(menuScreen);

        // ハブ → 各デモ
        dissolveButton.onClick.AddListener(() => GoTo(inventoryScreen));
        glassButton.onClick.AddListener(() => GoTo(fieldScreen));
        blurButton.onClick.AddListener(() => GoTo(gameplayScreen));
        powerOffButton.onClick.AddListener(GoToPowerOff);

    }

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current == null) return;

        // ハブが出ているときだけ、数字キーで移動する
        if (!menuScreen.activeSelf) return;
        if (quitController.IsOpen) return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame) GoTo(inventoryScreen);
        else if (Keyboard.current.digit2Key.wasPressedThisFrame) GoTo(fieldScreen);
        else if (Keyboard.current.digit3Key.wasPressedThisFrame) GoTo(gameplayScreen);
        else if (Keyboard.current.digit4Key.wasPressedThisFrame) GoToPowerOff();
    }

    public void BackToMenu()
    {
        GoTo(menuScreen);
    }

    // フェードで、to の画面に切り替える
    void GoTo(GameObject to)
    {
        transition.PlayFade(fadeDuration, () => ShowOnly(to)).Forget();
    }

    // 電源オフのデモ: ハブの上に、終了確認ダイアログを出す
    void GoToPowerOff()
    {
        if (transition.IsPlaying) return;

        hubMenu.Show(powerOffIndex);
        quitController.OpenDialog();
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
