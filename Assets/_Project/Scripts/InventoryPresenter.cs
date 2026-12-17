using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;

public class InventoryPresenter : MonoBehaviour
{
    [SerializeField] InventoryView view;
    [SerializeField] ScreenTransition transition;
    [SerializeField] DemoNavigator navigator;      // ハブに戻るときに使う
    [SerializeField] InputProvider input;

    readonly InventoryModel model = new();

    bool isPlaying;   // 溶ける演出の途中か

    // 演出やフェードの途中は、操作を受け付けない
    bool IsBusy => isPlaying || transition.IsPlaying;

    void Start()
    {
        // Model → View: アイテムの有無が変わったら、表示に伝える
        model.HasItem.Subscribe(hasItem => view.ShowItem(hasItem)).AddTo(this);

        // View → Presenter: 操作の知らせを受ける
        view.DiscardClicked.Subscribe(_ => Discard().Forget()).AddTo(this);

        // InputProvider → Presenter: インベントリが出ているときだけ受ける
        input.ExecutePressed
            .Where(_ => view.isActiveAndEnabled)
            .Subscribe(_ => DiscardOrRestock()).AddTo(this);

        input.BackPressed
            .Where(_ => view.isActiveAndEnabled)
            .Subscribe(_ => Back()).AddTo(this);
    }

    // アイテムがあれば捨てる。なければ元に戻す
    void DiscardOrRestock()
    {
        if (IsBusy) return;

        if (model.HasItem.CurrentValue) Discard().Forget();
        else model.Restock();
    }

    // カードを溶かしてから、アイテムをなくす
    async UniTask Discard()
    {
        if (IsBusy) return;

        isPlaying = true;

        RenderTexture captured = await transition.CaptureAsync();   // 今の画面を撮る
        await view.PlayDissolve(captured);
        model.Discard();

        isPlaying = false;
    }

    void Back()
    {
        if (IsBusy) return;

        navigator.BackToMenu();
    }
}
