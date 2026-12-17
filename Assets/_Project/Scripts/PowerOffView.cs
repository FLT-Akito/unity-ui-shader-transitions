using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PowerOffView : MonoBehaviour
{
    [SerializeField] Button restartButton;

    readonly Subject<Unit> spacePressed = new();

    public Observable<Unit> Restarted => restartButton.OnClickAsObservable()
                                         .Merge(spacePressed);

    void Update()
    {
        if (Keyboard.current == null) return;
        if (Keyboard.current.spaceKey.wasPressedThisFrame) spacePressed.OnNext(Unit.Default);
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
