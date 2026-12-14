using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class QuitController : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;

    [Header("画面")]
    [SerializeField] GameObject gameplayScreen;   
    [SerializeField] GameObject powerOffScreen;   
    [SerializeField] GameObject menuScreen;       

    [Header("確認ダイアログ")]
    [SerializeField] GameObject quitDialogRoot;   
    [SerializeField] Button quitButton;           
    [SerializeField] Button cancelButton;         
    [SerializeField] Button confirmButton;        

    [Header("電源オフ画面")]
    [SerializeField] Button restartButton;        // PowerOffScreen/Restart Button

    [Header("演出")]
    [SerializeField] Material powerOffMaterial;   
    [SerializeField] Material powerOnMaterial;    
    [SerializeField] float duration = 1.2f;

    static readonly int AspectID = Shader.PropertyToID("_Aspect");

    void Start()
    {
        quitDialogRoot.SetActive(false);

        quitButton.onClick.AddListener(OpenDialog);
        cancelButton.onClick.AddListener(CloseDialog);
        confirmButton.onClick.AddListener(PowerOff);
        restartButton.onClick.AddListener(PowerOn);
    }

    // 確認ダイアログを開く
    public void OpenDialog()
    {
        quitDialogRoot.SetActive(true);
        EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
    }

    // 確認ダイアログを閉じる
    void CloseDialog()
    {
        EventSystem.current.SetSelectedGameObject(null);
        quitDialogRoot.SetActive(false);
    }

    // 「終了する」：ダイアログごと電源オフの演出で消して、電源オフ画面へ
    void PowerOff()
    {
        transition.Play(powerOffMaterial, duration, ()=>
        {
           CloseDialog();
           gameplayScreen.SetActive(false);
           powerOffScreen.SetActive(true);

        },
        (material, t) =>
        {
            // 画面の横÷縦（中心の点を丸くするのに使う）
            material.SetFloat(AspectID,
                (float)Screen.width / (float)Screen.height);
        }).Forget();
    }

    // 「再起動」：電源オンの演出で、メニュー画面へ
    void PowerOn()
    {
        transition.Play(powerOnMaterial, duration, () =>
       {
           powerOffScreen.SetActive(false);
           menuScreen.SetActive(true);
       },
       (material, t) =>
       {
           // 画面の横÷縦（中心の点を丸くするのに使う）
           material.SetFloat(AspectID,
               (float)Screen.width / (float)Screen.height);
       }).Forget();
    }
}
