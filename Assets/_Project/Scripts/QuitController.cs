using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class QuitController : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;

    [Header("画面")]
    [SerializeField] GameObject powerOffScreen;   
    [SerializeField] GameObject menuScreen;       
    [SerializeField] GameObject menuHints;        // MenuScreen/KeyHints

    [Header("確認ダイアログ")]
    [SerializeField] GameObject quitDialogRoot;   
    [SerializeField] Button cancelButton;         
    [SerializeField] Button confirmButton;        

    [Header("電源オフ画面")]
    [SerializeField] Button restartButton;        // PowerOffScreen/Restart Button

    [Header("演出")]
    [SerializeField] Material powerOffMaterial;   
    [SerializeField] Material powerOnMaterial;    
    [SerializeField] float duration = 1.2f;

    public bool IsOpen => quitDialogRoot.activeSelf;   // 終了確認が出ているか

    static readonly int AspectID = Shader.PropertyToID("_Aspect");

    void Start()
    {
        quitDialogRoot.SetActive(false);

        cancelButton.onClick.AddListener(Cancel);
        confirmButton.onClick.AddListener(PowerOff);
        restartButton.onClick.AddListener(PowerOn);
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // 演出やフェードの途中は、キーを受け付けない
        if (transition.IsPlaying) return;

        if (quitDialogRoot.activeInHierarchy)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame) Cancel();
        }
        else if (powerOffScreen.activeInHierarchy)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame) PowerOn();
        }
    }

    // 確認ダイアログを開く
    public void OpenDialog()
    {
        quitDialogRoot.SetActive(true);
        menuHints.SetActive(false);   // 左下のキーの説明が重ならないように隠す
        EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
    }

    // 「やめる」：ダイアログを閉じる
    void Cancel()
    {
        if (transition.IsPlaying) return;

        CloseDialog();
    }

    // 確認ダイアログを閉じる
    void CloseDialog()
    {
        EventSystem.current.SetSelectedGameObject(null);
        quitDialogRoot.SetActive(false);
        menuHints.SetActive(true);
    }

    // 「終了する」：ダイアログごと電源オフの演出で消して、電源オフ画面へ
    void PowerOff()
    {
        transition.Play(powerOffMaterial, duration, ()=>
        {
           CloseDialog();
           menuScreen.SetActive(false);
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
