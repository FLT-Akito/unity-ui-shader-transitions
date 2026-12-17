using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;

public class EncounterPresenter : MonoBehaviour
{
    [SerializeField] EncounterView view;
    [SerializeField] ScreenTransition transition;
    [SerializeField] DemoNavigator navigator;   // ハブに戻るときに使う
    [SerializeField] InputProvider input;

    [Header("演出")]
    [SerializeField] Material shatterMaterial;
    [SerializeField] float duration = 2.6f;

    static readonly int ImpactID = Shader.PropertyToID("_Impact");
    static readonly int AspectID = Shader.PropertyToID("_Aspect");
    static readonly int GravityID = Shader.PropertyToID("_Gravity");

    bool isPlaying;   // 遭遇の演出の途中か

    // 演出やフェードの途中は、操作を受け付けない
    bool IsBusy => isPlaying || transition.IsPlaying;

    void Start()
    {
        // スペース: フィールド画面が出ているときだけ遭遇する
        input.ExecutePressed
            .Where(_ => view.IsFieldShown && !IsBusy)
            .Subscribe(_ => EncounterAsync().Forget()).AddTo(this);

        // Esc: フィールド画面か戦闘画面が出ているときだけハブに戻る
        input.BackPressed
            .Where(_ => view.IsFieldShown || view.IsBattleShown)
            .Where(_ => !IsBusy)
            .Subscribe(_ => navigator.BackToMenu()).AddTo(this);
    }

    // 敵と遭遇したときの全体の流れ
    async UniTask EncounterAsync()
    {
        isPlaying = true;

        // フィールド画面を隠す前に、割れ始める位置と、描く先を用意する
        Vector2 impact = view.GetImpactUV();
        RenderTexture fieldTexture = view.PrepareFieldTexture();

        await view.ShowMarkAsync();
        await UniTask.Delay(300, ignoreTimeScale: true);

        await transition.Play(shatterMaterial, duration, view.SwitchToBattle,
            (material, t) =>
            {
                SetShatter(material, impact);
                view.UpdateBattleScreen(t);
            }, fieldTexture);

        view.RestoreField();

        isPlaying = false;
    }

    // ガラス割れのシェーダーに、割れ始める位置・画面の縦横比・重力の向きを渡す
    void SetShatter(Material material, Vector2 impact)
    {
        material.SetVector(ImpactID, impact);
        material.SetFloat(AspectID, (float)Screen.width / Screen.height);
        material.SetVector(GravityID, Vector2.down);
    }
}
