using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SaveSlotPanel : BasePanel
{
    [Header("槽位列表")]
    [SerializeField] private SaveSlotEntry[] slotEntries;

    [Header("删除确认")]
    [SerializeField] private GameObject deleteConfirmation;
    [SerializeField] private TMP_Text deleteConfirmationText;
    [SerializeField] private Button confirmDeleteButton;
    [SerializeField] private Button cancelDeleteButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button backButton;

    private SaveManager saveManager;
    private Action<int> slotSelected;
    private int pendingDeleteSlot;

    private void OnEnable()
    {
        confirmDeleteButton.onClick.AddListener(HandleConfirmDeleteButtonClicked);
        cancelDeleteButton.onClick.AddListener(HandleCancelDeleteButtonClicked);
        closeButton.onClick.AddListener(HandleCloseButtonClicked);
        backButton.onClick.AddListener(HandleCloseButtonClicked);
    }

    private void OnDisable()
    {
        confirmDeleteButton.onClick.RemoveListener(HandleConfirmDeleteButtonClicked);
        cancelDeleteButton.onClick.RemoveListener(HandleCancelDeleteButtonClicked);
        closeButton.onClick.RemoveListener(HandleCloseButtonClicked);
        backButton.onClick.RemoveListener(HandleCloseButtonClicked);
        slotSelected = null;
    }

    internal void BindSlotSelected(Action<int> onSelected)
    {
        slotSelected = onSelected;
    }

    public override void OpenPanel(string panelName)
    {
        base.OpenPanel(panelName);
        saveManager = GameRoot.Instance.Save;
        HideDeleteConfirmation();
        RefreshEntries();
    }

    private void RefreshEntries()
    {
        SaveSlotSummary[] summaries = saveManager.GetSlotSummaries();
        for (int i = 0; i < slotEntries.Length; i++)
        {
            slotEntries[i].Configure(
                summaries[i],
                HandleSlotSelected,
                HandleDeleteRequested);
        }
    }

    private void HandleSlotSelected(int slotNumber)
    {
        slotSelected(slotNumber);
    }

    private void HandleDeleteRequested(int slotNumber)
    {
        pendingDeleteSlot = slotNumber;
        deleteConfirmationText.text = $"确定删除槽位 {slotNumber}?";
        deleteConfirmation.SetActive(true);
    }

    private void HandleConfirmDeleteButtonClicked()
    {
        saveManager.DeleteSlot(pendingDeleteSlot);
        HideDeleteConfirmation();
        RefreshEntries();
    }

    private void HandleCancelDeleteButtonClicked()
    {
        HideDeleteConfirmation();
    }

    private void HandleCloseButtonClicked()
    {
        GameRoot.Instance.UI.ClosePanel(UIConst.SaveSlotPanel);
    }

    private void HideDeleteConfirmation()
    {
        pendingDeleteSlot = 0;
        deleteConfirmation.SetActive(false);
    }
}
