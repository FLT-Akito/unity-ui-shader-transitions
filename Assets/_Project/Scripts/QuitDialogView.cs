using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class QuitDialogView : MonoBehaviour
{
    [SerializeField] Button cancelButton;
    [SerializeField] Button confirmButton;

    readonly Subject<Unit> escPressed = new();

    public Observable<Unit> Canceled => cancelButton.OnClickAsObservable().Merge(escPressed);
    public Observable<Unit> Confirmed => confirmButton.OnClickAsObservable();

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame) escPressed.OnNext(Unit.Default);
    }

    public void Show()
    {
        gameObject.SetActive(true);
        EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
    }

    public void Hide()
    {
        EventSystem.current.SetSelectedGameObject(null);
        gameObject.SetActive(false);
    }
}
