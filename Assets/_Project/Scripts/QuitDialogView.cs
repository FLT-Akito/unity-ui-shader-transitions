using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class QuitDialogView : MonoBehaviour
{
    [SerializeField] Button cancelButton;
    [SerializeField] Button confirmButton;

    public Observable<Unit> Canceled => cancelButton.OnClickAsObservable();
    public Observable<Unit> Confirmed => confirmButton.OnClickAsObservable();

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
