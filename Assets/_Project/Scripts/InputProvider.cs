using R3;
using UnityEngine;
using UnityEngine.InputSystem;

// キー操作を1か所で調べて、押されたことだけを知らせる
public class InputProvider : MonoBehaviour
{
    [SerializeField] InputActionReference executeAction;   // スペース
    [SerializeField] InputActionReference backAction;      // Esc
    [SerializeField] InputActionReference[] openActions;   // 数字キー 1〜4

    readonly Subject<Unit> executePressed = new();
    readonly Subject<Unit> backPressed = new();
    readonly Subject<int> openPressed = new();

    public Observable<Unit> ExecutePressed => executePressed;
    public Observable<Unit> BackPressed => backPressed;
    public Observable<int> OpenPressed => openPressed;

    void Update()
    {
        if (executeAction.action.WasPressedThisFrame()) executePressed.OnNext(Unit.Default);
        if (backAction.action.WasPressedThisFrame()) backPressed.OnNext(Unit.Default);

        for (int i = 0; i < openActions.Length; i++)
        {
            if (openActions[i].action.WasPressedThisFrame()) openPressed.OnNext(i);
        }
    }
}
