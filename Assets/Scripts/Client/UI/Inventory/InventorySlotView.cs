using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.EventSystems;

// 加载一个背包格的视图内容
[DisallowMultipleComponent]
// [RequireComponent(typeof(Button))]
public class InventorySlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Header("槽位显示")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text quantityText;
    // [SerializeField] private GameObject selectedObject; // 选中状态的选中框
    [SerializeField] private Animator UISelectAni; // 选中动画
    [SerializeField] private Animator UIMouseOverAni; // 鼠标悬停动画


    private int slotIndex;
    private Action<int> clickCallback;

    private bool hasItem;
    private bool isSelected;

    public void Initialize(int index, Action<int> onClicked)
    {
        slotIndex = index;
        clickCallback = onClicked;

        // 增加鼠标动画的组件初始化
        // UISelectAni = transform.Find("Select Ani");
        // UIMouseOverAni = transform.Find("Mouse Over Ani");
        isSelected = false;
        UISelectAni.gameObject.SetActive(false);
        UIMouseOverAni.gameObject.SetActive(false);
    }

    public void Refresh(InventorySlot slot, bool selected)
    {
        hasItem = !slot.IsEmpty;

        // button.interactable = hasItem;
        iconImage.gameObject.SetActive(hasItem);
        quantityText.gameObject.SetActive(hasItem);
        //
        RefreshSelectedAnimation(hasItem && selected);

        if (!hasItem)
        {
            iconImage.sprite = null;
            quantityText.text = string.Empty;
            return;
        }

        iconImage.sprite = slot.ItemInfo.ItemIcon;
        quantityText.text = slot.Quantity.ToString();
    }

    // 刷新选中状态的动画，有点问题，每次选择都要重新加载全部的背包物品
    private void RefreshSelectedAnimation(bool selected)
    {
        if (isSelected == selected)
        {
            return;
        }

        isSelected = selected;

        if (!isSelected)
        {
            UISelectAni.gameObject.SetActive(false);
            return;
        }

        UISelectAni.gameObject.SetActive(true);
        UISelectAni.GetComponent<Animator>().SetTrigger("In");
    }



    public void OnPointerEnter(PointerEventData eventData)
    {
        Debug.Log($"鼠标进入槽位 {slotIndex}");
        if (!hasItem)
        {
            return;
        }
        UIMouseOverAni.gameObject.SetActive(true);
        UIMouseOverAni.GetComponent<Animator>().SetTrigger("In");

    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Debug.Log($"鼠标离开槽位 {slotIndex}");
        if (!hasItem)
        {
            return;
        }
        UIMouseOverAni.GetComponent<Animator>().SetTrigger("Out");
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log($"鼠标点击槽位 {slotIndex}");
        if (!hasItem || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }
        clickCallback?.Invoke(slotIndex);

    }
}
