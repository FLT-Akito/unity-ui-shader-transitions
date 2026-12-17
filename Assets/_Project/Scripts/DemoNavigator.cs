using Cysharp.Threading.Tasks;
using UnityEngine;

public class DemoNavigator : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;

    [Header("画面")]
    [SerializeField] GameObject menuScreen;       // ハブ
    [SerializeField] GameObject inventoryScreen;  // 1. ディゾルブ
    [SerializeField] GameObject fieldScreen;      // 2. ガラス割れ（割る前）
    [SerializeField] GameObject battleScreen;     // 2. ガラス割れ（割った後）
    [SerializeField] GameObject gameplayScreen;   // 3. ブラー

    [Header("演出")]
    [SerializeField] float fadeDuration = 0.8f;   // 黒くなる＋戻る の合計（秒）

    void Start()
    {
        // 最初はハブだけを表示する
        ShowOnly(menuScreen);
    }

    public void OpenInventory() => GoTo(inventoryScreen);
    public void OpenField() => GoTo(fieldScreen);
    public void OpenGameplay() => GoTo(gameplayScreen);
    public void BackToMenu() => GoTo(menuScreen);

    // フェードで、to の画面に切り替える
    void GoTo(GameObject to)
    {
        transition.PlayFade(fadeDuration, () => ShowOnly(to)).Forget();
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
