using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SaveSlotEntry : MonoBehaviour
{
    [Header("槽位控件")]
    [SerializeField] private Button selectButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private TMP_Text slotTitleText;
    [SerializeField] private TMP_Text summaryText;

    private int slotNumber;
    private Action<int> selectAction;
    private Action<int> deleteAction;

    private void OnEnable()
    {
        selectButton.onClick.AddListener(HandleSelectButtonClicked);
        deleteButton.onClick.AddListener(HandleDeleteButtonClicked);
    }

    private void OnDisable()
    {
        selectButton.onClick.RemoveListener(HandleSelectButtonClicked);
        deleteButton.onClick.RemoveListener(HandleDeleteButtonClicked);
    }

    public void Configure(
        SaveSlotSummary summary,
        Action<int> selectAction,
        Action<int> deleteAction)
    {
        slotNumber = summary.SlotNumber;
        this.selectAction = selectAction;
        this.deleteAction = deleteAction;

        slotTitleText.text = $"槽位 {slotNumber}";
        summaryText.text = GetSummaryText(summary);
        selectButton.interactable = summary.State != SaveSlotState.Corrupted;
        deleteButton.gameObject.SetActive(summary.State != SaveSlotState.Empty);
    }

    private static string GetSummaryText(SaveSlotSummary summary)
    {
        switch (summary.State)
        {
            case SaveSlotState.Empty:
                return "空槽位";
            case SaveSlotState.NoActiveRun:
                return $"暂无进行中的游戏\n更新: {FormatTime(summary.UpdatedAtUtc)}";
            case SaveSlotState.ActiveRun:
                return $"下一波: {summary.NextWave}    等级: {summary.PlayerLevel}\n更新: {FormatTime(summary.UpdatedAtUtc)}";
            default:
                return "存档已损坏 请先删除";
        }
    }

    private static string FormatTime(string utcTime)
    {
        if (!DateTime.TryParse(
            utcTime,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out DateTime parsedTime))
        {
            return utcTime;
        }

        return parsedTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    }

    private void HandleSelectButtonClicked()
    {
        selectAction?.Invoke(slotNumber);
    }

    private void HandleDeleteButtonClicked()
    {
        deleteAction?.Invoke(slotNumber);
    }
}
