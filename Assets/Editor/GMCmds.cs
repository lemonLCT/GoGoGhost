using System.IO;
using System.Linq;

using UnityEditor;


public static class GMCmds
{
    private const string PlayerPanelScriptPath = "Assets/Scripts/UI/PlayerPanel/PlayerPanel.cs";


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

    