using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;
    [SerializeField] GameObject menuScreen;
    [SerializeField] GameObject stageSelectScreen;
    [SerializeField] Button dissolveButton;
    [SerializeField] Button stageBackButton;
    [SerializeField] Material dissolveMaterial;

    void Start()
    {
        menuScreen.SetActive(true);
        stageSelectScreen.SetActive(false);

        dissolveButton.onClick.AddListener(() => Switch(menuScreen,stageSelectScreen));
        stageBackButton.onClick.AddListener(() => Switch(stageSelectScreen,menuScreen));
    }

    void Switch(GameObject from, GameObject to)
    {
        transition.Play(dissolveMaterial,1.2f,() =>
        {
            from.SetActive(false);
            to.SetActive(true);
        }).Forget();
    }
}
