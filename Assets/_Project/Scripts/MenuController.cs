using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    [SerializeField] ScreenTransition transition;

    [Header("画面")]
    [SerializeField] GameObject menuScreen;
    [SerializeField] GameObject stageSelectScreen;
    [SerializeField] GameObject powerOffScreen;

    [Header("ボタン")]
    [SerializeField] Button dissolveButton;
    [SerializeField] Button stageBackButton;
    [SerializeField] Button powerOffButton;
    [SerializeField] Button restartButton;

    [Header("マテリアル")]
    [SerializeField] Material dissolveMaterial;
    [SerializeField] Material powerOffMaterial;
    [SerializeField] Material powerOnMaterial;
    
    void Start()
    {
        menuScreen.SetActive(true);
        stageSelectScreen.SetActive(false);
        powerOffScreen.SetActive(false);

        dissolveButton.onClick.AddListener(() => Switch(menuScreen,stageSelectScreen,
                                                         dissolveMaterial,1.2f));

        stageBackButton.onClick.AddListener(() => Switch(stageSelectScreen,menuScreen,
                                                         dissolveMaterial,1.2f));

        powerOffButton.onClick.AddListener(() => Switch(menuScreen,powerOffScreen,
                                                        powerOffMaterial,1.2f));

        restartButton.onClick.AddListener(() => Switch(powerOffScreen,menuScreen,
                                                       powerOnMaterial, 1.2f));
    }

    void Switch(GameObject from, GameObject to, Material material, float duration)
    {
        transition.Play(material,duration,() =>
        {
            from.SetActive(false);
            to.SetActive(true);
        }).Forget();
    }
}
