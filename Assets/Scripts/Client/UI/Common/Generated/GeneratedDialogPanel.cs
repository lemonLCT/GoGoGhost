using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class GeneratedDialogPanel : BasePanel
{
    [Serializable]
    private sealed class Choice
    {
        [SerializeField] private Button button;
        [SerializeField] private string key;
        [SerializeField] private bool close;

        private UnityAction onClick;

        public string Key => key;
        public bool Close => close;

        public void Subscribe(Action<Choice> select)
        {
            onClick ??= () => select(this);
            button.onClick.AddListener(onClick);
        }

        public void Unsubscribe() => button.onClick.RemoveListener(onClick);
    }

    [Serializable]
    private sealed class Column
    {
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text body;

        public void SetContent(string title, string value)
        {
            heading.text = title;
            body.text = value;
        }
    }

    [Header("对话框内容")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Choice[] choices;
    [SerializeField] private Column[] columns = Array.Empty<Column>();

    public event Action<string> Selected;

    private void OnEnable()
    {
        foreach (Choice choice in choices)
            choice.Subscribe(Select);
    }

    private void OnDisable()
    {
        foreach (Choice choice in choices)
            choice.Unsubscribe();
    }

    public void SetContent(string title, string body)
    {
        titleText.text = title;
        bodyText.text = body;
    }

    public void SetColumn(int index, string heading, string body)
    {
        columns[index].SetContent(heading, body);
    }

    private void Select(Choice choice)
    {
        // 先关闭旧窗口，订阅方在回调中可以重新打开同名面板。
        if (choice.Close)
            GameRoot.Instance.UI.ClosePanel(PanelName);
        Selected?.Invoke(choice.Key);
    }
}
