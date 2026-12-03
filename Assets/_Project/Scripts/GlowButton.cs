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
    [SerializeField] Image glowImage;

    static readonly int HoverID = Shader.PropertyToID("_Hover");
    static readonly int PressID = Shader.PropertyToID("_Press");
    static readonly int SizeID = Shader.PropertyToID("_Size");
    static readonly int PadID = Shader.PropertyToID("_Pad");

    Image image;
    Material material;
    Material glowMaterial;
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

        //光用の Image のマテリアルも複製する
        if(glowImage != null)
        {
            glowMaterial = new Material(glowImage.material);
            glowImage.material = glowMaterial;
        }
    }

    void Start()
    {
        UpdateSize();
    }

    // ボタンの大きさが変わったときに Unity が呼ぶ
    void OnRectTransformDimensionsChange()
    {
        if(material != null) UpdateSize();
    }

    void UpdateSize()
    {
        Vector2 size = rectTransform.rect.size;
        material.SetVector(SizeID,new Vector4(size.x,size.y,0,0));

        //光用の Image の大きさと、はみ出している幅を渡す
        if(glowMaterial != null)
        {
            Vector2 glowSize = glowImage.rectTransform.rect.size;
            glowMaterial.SetVector(SizeID,new Vector4(glowSize.x,glowSize.y,0,0));
            glowMaterial.SetFloat(PadID,(glowSize.x - size.x) * 0.5f);
        }
    }

    void Update()
    {
        // 今の値を、目指す値に少しずつ近づける
        hover = Mathf.MoveTowards(hover, hoverTarget, hoverSpeed * Time.unscaledDeltaTime);
        press = Mathf.MoveTowards(press, 0f, Time.unscaledDeltaTime / pressFadeTime);

        material.SetFloat(HoverID,hover);
        material.SetFloat(PressID,press);

        //光用の Image にも同じ値を渡す
        if(glowMaterial != null)
        {
            glowMaterial.SetFloat(HoverID,hover);
            glowMaterial.SetFloat(PressID,press);
        }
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
        if (glowMaterial != null) Destroy(glowMaterial);
    }

    void OnDisable()
    {
        hover = 0f;
        hoverTarget = 0f;
        press = 0f;
        transform.localScale = Vector3.one;
    }
}
