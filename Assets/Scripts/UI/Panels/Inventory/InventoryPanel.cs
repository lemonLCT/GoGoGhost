using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class InventoryPanel : BasePanel
{
    [Header("按钮引用")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Button useButton;

    [Header("槽位引用")]
    [SerializeField] private InventorySlotView slotPrefab;  // 
    [SerializeField] private Transform slotContainer;

    [Header("详情面板")]
    [SerializeField] private GameObject detailPanel;
    [SerializeField] private Image detailIconImage;
    [SerializeField] private TMP_Text detailNameText;
    [SerializeField] private TMP_Text detailDescriptionText;
    [SerializeField] private TMP_Text detailQuantityText;
    [SerializeField] private TMP_Text detailTypeText;

    // 存储所有背包槽位的视图
    private readonly List<InventorySlotView> slotViews =
        new List<InventorySlotView>();
    
    private InventoryManager inventoryManager;
    private PlayerController playerController;
    // 当前选中的槽位索引，-1表示未选中
    private int selectedSlotIndex = -1;

    private void Awake()
    {
        inventoryManager = GameRoot.Instance.Inventory;
        playerController = FindAnyObjectByType<PlayerController>();   // 需要优化，全局搜索费时间

        CreateSlotViews();  //根据背包容量初始化视图
    }


     private void OnEnable()
    {
        selectedSlotIndex = -1;

        closeButton.onClick.AddListener(OnCloseButtonClicked);  // 关闭按钮只请求 GameManager 退出背包状态。
        useButton.onClick.AddListener(OnUseButtonClicked);  // 使用按钮请求 PlayerController 使用当前选中槽位的物品。
        inventoryManager.InventoryChanged += HandleInventoryChanged;    // 订阅背包变化事件，刷新UI

        RefreshAll();  // 出现时刷新一次背包UI显示
    }

    private void OnDisable()
    {
        closeButton.onClick.RemoveListener(OnCloseButtonClicked);
        useButton.onClick.RemoveListener(OnUseButtonClicked);
        inventoryManager.InventoryChanged -= HandleInventoryChanged;
    }



    
    // 创建容量上限的slot窗格
    private void  CreateSlotViews()
    {
        for (int i = 0; i < inventoryManager.Capacity; i++)
        {
            InventorySlotView slotView =
                Instantiate(slotPrefab, slotContainer);

            slotView.Initialize(i, HandleSlotClicked);
            slotViews.Add(slotView);
        }
    }
    private void HandleSlotClicked(int slotIndex)
    {
        if (slotIndex == selectedSlotIndex){return;} // 如果点击的是当前选中的槽位，则不做任何操作
        selectedSlotIndex = slotIndex;

        RefreshAll();
    }

    // 背包物品发生变化的处理逻辑
    private void HandleInventoryChanged()
    {
        RefreshAll();
    }

    // 刷新槽位UI内容
    private void RefreshAll()
    {
        // 刷新时详情也要更新，没有则什么都不显示
        if (selectedSlotIndex >= 0 &&
            inventoryManager.Slots[selectedSlotIndex].IsEmpty)
        {
            selectedSlotIndex = -1;
        }

        for (int i = 0; i < slotViews.Count; i++)
        {
            bool isSelected = i == selectedSlotIndex;

            slotViews[i].Refresh(
                inventoryManager.Slots[i],
                isSelected);
            // slotViews[i].Refresh(inventoryManager.Slots[i]);
        }

        RefreshDetails();
    }
    // 刷新选择到的物品的详细信息
    private void RefreshDetails()
    {
        bool hasSelection = selectedSlotIndex >= 0;

        detailPanel.SetActive(hasSelection);
        useButton.gameObject.SetActive(hasSelection);

        if (!hasSelection)
        {
            return;
        }

        InventorySlot slot =
            inventoryManager.Slots[selectedSlotIndex];
        ItemsBase item = slot.ItemInfo;
        detailTypeText.text = GetItemTypeText(item.ItemType);

        detailIconImage.sprite = item.ItemIcon;
        detailNameText.text = item.ItemName;
        detailDescriptionText.text = item.Description;
        detailQuantityText.text = $" × {slot.Quantity}";

        useButton.interactable = item.CanUse;
    }

    // 根据物品类型返回对应的中文描述
    private string GetItemTypeText(ItemType itemType)
    {
        switch (itemType)
        {
            case ItemType.Weapon:
                return "武器";

            case ItemType.Skill:
                return "技能";

            case ItemType.Medicine:
                return "药品";

            case ItemType.Prop:
                return "道具";

            default:
                return "未分类";
        }
    }


    // 关闭按钮只请求 GameManager 退出背包状态。
    private void OnCloseButtonClicked()
    {
        GameRoot.Instance.Game.CloseInventory();
    }

    // 使用按钮请求 PlayerController 使用当前选中槽位的物品。
    private void OnUseButtonClicked()
    {
        GameObject playerObject = playerController.gameObject;

        ItemUseContext context = new ItemUseContext(
            playerObject,
            playerObject,
            inventoryManager);

        inventoryManager.TryUseItem(
            selectedSlotIndex,
            context);
    }


    // 背包面板关闭后保留对象，避免重新创建所有槽位。
    public override void ClosePanel(string panelName)
    {
        gameObject.SetActive(false);
    }

}
