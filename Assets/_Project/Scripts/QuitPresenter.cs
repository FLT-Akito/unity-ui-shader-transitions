using R3;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class QuitPresenter : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;
    [SerializeField] InputProvider input;

    [Header("画面")]
    [SerializeField] QuitDialogView dialog;       
    [SerializeField] PowerOffView powerOffView;
    [SerializeField] GameObject menuScreen;       

    [Header("演出")]
    [SerializeField] Material powerOffMaterial;   
    [SerializeField] Material powerOnMaterial;    
    [SerializeField] float duration = 1.2f;

    readonly ReactiveProperty<bool> isOpen = new(false);
    public ReadOnlyReactiveProperty<bool> IsOpen => isOpen;

    static readonly int AspectID = Shader.PropertyToID("_Aspect");

    void Start()
    {
        dialog.Hide();

        dialog.Canceled.Subscribe(_ => Cancel()).AddTo(this);
        dialog.Confirmed.Subscribe(_ => PowerOff()).AddTo(this);
        powerOffView.Restarted.Subscribe(_ => PowerOn()).AddTo(this);

        // Esc: 終了確認が出ているときだけ「やめる」
        input.BackPressed
            .Where(_ => dialog.isActiveAndEnabled)
            .Subscribe(_ => Cancel()).AddTo(this);

        // スペース: 電源オフ画面が出ているときだけ「再起動」
        input.ExecutePressed
            .Where(_ => powerOffView.isActiveAndEnabled)
            .Subscribe(_ => PowerOn()).AddTo(this);
    }

    // 確認ダイアログを開く
    public void OpenDialog()
    {
        if (transition.IsPlaying) return;

        dialog.Show();
        isOpen.Value = true;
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
        dialog.Hide();
        isOpen.Value = false;
    }

    // 「終了する」：ダイアログごと電源オフの演出で消して、電源オフ画面へ
    void PowerOff()
    {
        transition.Play(powerOffMaterial, duration, () =>
      {
          CloseDialog();
          menuScreen.SetActive(false);
          powerOffView.Show();
      },
      SetAspect).Forget();
    }

    // 「再起動」：電源オンの演出で、メニュー画面へ
    void PowerOn()
    {
        transition.Play(powerOnMaterial, duration, () =>
        {
            powerOffView.Hide();
            menuScreen.SetActive(true);
        },
        SetAspect).Forget();
    }

    void SetAspect(Material material, float t)
    {
        material.SetFloat(AspectID, (float)Screen.width / Screen.height);
    }
}
