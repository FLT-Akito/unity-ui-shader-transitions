using UnityEngine;
using UnityEngine.UI;

public class OptionalArt : MonoBehaviour
{
    [Header("アセット（入っていない環境では空になる）")]
    [SerializeField] Sprite swordSprite;
    [SerializeField] GameObject droneModel;                    
    [SerializeField] GameObject pilotModel;                     
    [SerializeField] RuntimeAnimatorController pilotAnimator;

    [Header("切り替える場所")]
    [SerializeField] Image itemIcon;

    [Header("ドローン")]                                         
    [SerializeField] Transform droneSpawn;                      
    [SerializeField] GameObject droneCamera;                    
    [SerializeField] GameObject droneModelView;                 
    [SerializeField] Image droneShape;

    [Header("戦闘画面のドローン（左・中央・右）")]
    [SerializeField] Transform battleDroneSpawn;
    [SerializeField] GameObject battleDroneCamera;
    [SerializeField] GameObject[] battleDroneViews;
    [SerializeField] Image[] battleDroneShapes;

    [Header("パイロット")]                                    
    [SerializeField] Transform pilotSpawn;                    
    [SerializeField] GameObject pilotCamera;                  
    [SerializeField] GameObject pilotModelView;               
    [SerializeField] Image pilotShape;
    [SerializeField] GameObject pilotBackCamera;
    [SerializeField] GameObject pilotBackView;

    [Header("モデルを写す画面")]                              
    [SerializeField] GameObject fieldScreen;                  
    [SerializeField] GameObject battleScreen;                 

    GameObject drone;
    GameObject pilot;

    void Awake()
    {
        ApplySword();

        drone = ShowModel(droneModel, droneSpawn, 
                          droneModelView, droneShape);

        if (drone != null) ShowBattleDrones();

        pilot = ShowModel(pilotModel, pilotSpawn, 
                          pilotModelView, pilotShape);

        if (pilot != null)
        {
            pilot.GetComponent<Animator>().runtimeAnimatorController = pilotAnimator;
            pilotBackView.SetActive(true);
        }
    }

    void Update()
    {
        bool isField = fieldScreen.activeInHierarchy;
        bool isBattle = battleScreen.activeInHierarchy;

        droneCamera.SetActive(drone != null && isField);
        battleDroneCamera.SetActive(drone != null && isBattle);
        pilotCamera.SetActive(pilot != null && isField);
        pilotBackCamera.SetActive(pilot != null && isBattle);
    }

    void ApplySword()
    {
        if(swordSprite == null) return;

        itemIcon.sprite = swordSprite;
    }

    GameObject ShowModel(GameObject model, Transform spawn,
                        GameObject modelView, Image shape)
    {
        if(model == null) return null;

        GameObject instance = SpawnModel(model, spawn);

        modelView.SetActive(true);
        shape.enabled = false;

        return instance;
    }

    // モデルを spawn の子として置き、UIModel レイヤーにする
    GameObject SpawnModel(GameObject model, Transform spawn)
    {
        GameObject instance = Instantiate(model, spawn);
        SetLayer(instance, LayerMask.NameToLayer("UIModel"));

        return instance;
    }

    void SetLayer(GameObject root, int layer)
    {
        foreach(Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = layer;
        }
    }

    // 戦闘画面用のドローンを置き、四角からモデルの映像に切り替える
    void ShowBattleDrones()
    {
        SpawnModel(droneModel, battleDroneSpawn);

        for (int i = 0; i < battleDroneViews.Length; i++)
        {
            battleDroneViews[i].SetActive(true);
            battleDroneShapes[i].enabled = false;
        }
    }
}
