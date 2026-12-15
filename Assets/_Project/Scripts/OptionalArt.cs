using UnityEngine;
using UnityEngine.UI;

public class OptionalArt : MonoBehaviour
{
    [Header("アセット（入っていない環境では空になる）")]
    [SerializeField] Sprite swordSprite;

    [Header("切り替える場所")]
    [SerializeField] Image itemIcon;

    void Awake()
    {
        ApplySword();
    }

    void ApplySword()
    {
        if(swordSprite == null) return;

        itemIcon.sprite = swordSprite;
    }
}
