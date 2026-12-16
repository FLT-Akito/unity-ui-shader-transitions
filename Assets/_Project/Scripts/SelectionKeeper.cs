using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 何も選ばれていないときは、最初の項目を選ぶ
public class SelectionKeeper : MonoBehaviour
{
    [SerializeField] Selectable first;   // 最初に選ぶ項目

    void Update()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        // 画面に出ている物が選ばれていれば、何もしない
        if (selected != null && selected.activeInHierarchy) return;
        if (!first.IsInteractable()) return;

        first.Select();
    }
}
