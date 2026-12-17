using R3;
using UnityEngine;

public class HubPresenter : MonoBehaviour
{
    [SerializeField] HubView view;
    [SerializeField] HubPreview preview;
    [SerializeField] DemoNavigator navigator;
    [SerializeField] QuitPresenter quitPresenter;
    [SerializeField] InputProvider input;

    readonly HubModel model = new();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Model → View: 状態が変わったら、表示に伝える
        model.Current.Subscribe(index =>
        {
            view.Show(index);
            preview.Show(index);
        }).AddTo(this);

        model.IsStopped.Subscribe(stopped =>
        {
            view.SetStopped(stopped);
            preview.SetStopped(stopped);
        }).AddTo(this);

        // View → Model: 操作の知らせを受けて、状態を変える
        view.Selected.Subscribe(index => model.Select(index)).AddTo(this);
        view.Submitted.Subscribe(index => Open(index)).AddTo(this);

        // InputProvider → Presenter: ハブを操作できるときだけ受ける
        input.OpenPressed
            .Where(_ => view.isActiveAndEnabled && !model.IsStopped.CurrentValue)
            .Subscribe(index => OpenByNumber(index)).AddTo(this);

        quitPresenter.IsOpen.Subscribe(isOpen => model.SetStopped(isOpen)).AddTo(this);
    }

    // 数字キー: 項目を選んでから開く
    void OpenByNumber(int index)
    {
        view.Select(index);
        Open(index);
    }

    void Open(int index)
    {
        model.Select(index);

        switch(index)
        {
            case 0: navigator.OpenInventory(); break;   // ディゾルブ
            case 1: navigator.OpenField(); break;       // ガラス割れ
            case 2: navigator.OpenGameplay(); break;    // 背景ブラー
            case 3: quitPresenter.OpenDialog(); break; // 電源オフ
        }
    }
 
}
