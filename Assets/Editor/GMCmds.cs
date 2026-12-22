using UnityEditor;

public static class GMCmds
{
    [MenuItem("GM/UI/PlayerPanel/Open")]
    public static void OpenPlayerPanel()
    {
        GameRoot.Instance.UI.OpenPanel(UIConst.PlayerPanel);
    }

    [MenuItem("GM/UI/PlayerPanel/Close")]
    public static void ClosePlayerPanel()
    {
        GameRoot.Instance.UI.ClosePanel(UIConst.PlayerPanel);
    }
}
