using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public sealed class MainMenuButtonFocus : MonoBehaviour, IPointerEnterHandler, ISelectHandler
{
    [Header("菜单共用的指示箭头")]
    [SerializeField] private RectTransform arrow;

    public void OnPointerEnter(PointerEventData eventData) => ShowArrow();

    public void OnSelect(BaseEventData eventData) => ShowArrow();

    private void ShowArrow()
    {
        // 保留箭头相对按钮左边缘的锚点和偏移，避免按屏幕坐标重复换算。
        arrow.SetParent(transform, false);
    }
}
