using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class GlowButton : MonoBehaviour, IPointerEnterHandler,
                          IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
{
    [SerializeField] float hoverSpeed = 8f;
    [SerializeField] float pressFadeTime = 0.3f; //フラッシュが消えるまでの秒数
    [SerializeField] float pressScale = 0.95f;   // 押したときの大きさ

    static readonly int HoverID = Shader.PropertyToID("_Hover");
    static readonly int PressID = Shader.PropertyToID("_Press");
    static readonly int SizeID = Shader.PropertyToID("_Size");

    Image image;
    Material material;
    RectTransform rectTransform;

    float hover;         // 今の _Hover の値
    float hoverTarget;   // 目指している _Hover の値（0 か 1）
    float press;         // 今の _Press の値

    void Awake()
    {
        image = GetComponent<Image>();
        rectTransform = (RectTransform)transform;

        // ボタンごとにマテリアルを複製する
        material = new Material(image.material);
        image.material = material;  
    }

    void Start()
    {
        UpdateSize();
    }

    // ボタンの大きさが変わったときに Unity が呼ぶ
    void OectTransformDimensionsChange()
    {
        if(material != null) UpdateSize();
    }

    void UpdateSize()
    {
        Vector2 size = rectTransform.rect.size;
        material.SetVector(SizeID,new Vector4(size.x,size.y,0,0));
    }

    void Update()
    {
        // 今の値を、目指す値に少しずつ近づける
        hover = Mathf.MoveTowards(hover, hoverTarget, hoverSpeed * Time.deltaTime);
        press = Mathf.MoveTowards(press, 0f, Time.deltaTime / pressFadeTime);

        material.SetFloat(HoverID,hover);
        material.SetFloat(PressID,press);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hoverTarget = 1f;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hoverTarget = 0f;
        transform.localScale = Vector3.one;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        press = 1f;
        transform.localScale = Vector3.one * pressScale;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        transform.localScale = Vector3.one;
    }

    void OnDestroy()
    {
        if(material != null) Destroy(material);
    }
}
