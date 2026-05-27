using UnityEngine;

[DisallowMultipleComponent]
public class PlayerPanel : BasePanel
{
    public const string PanelKey = "PlayerPanel";

    public override void ClosePanel(string panelName)
    {
        gameObject.SetActive(false);
    }

    public void OpenPanel()
    {
        OpenPanel(PanelKey);
    }

    public void ClosePanel()
    {
        ClosePanel(PanelKey);
    }
}
