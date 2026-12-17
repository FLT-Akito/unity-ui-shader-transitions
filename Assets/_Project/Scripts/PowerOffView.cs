using R3;
using UnityEngine;
using UnityEngine.UI;

public class PowerOffView : MonoBehaviour
{
    [SerializeField] Button restartButton;

    public Observable<Unit> Restarted => restartButton.OnClickAsObservable();

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
