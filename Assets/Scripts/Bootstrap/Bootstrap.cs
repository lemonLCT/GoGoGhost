using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class Bootstrap : MonoBehaviour
{
    internal const string MenuScene = "MainMenuScene";
    internal const string GameplayScene = "Scene_Demo";

    [Header("常驻管理器")]
    [SerializeField] private GameRoot gameRoot;

    [Header("启动界面")]
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private Image progressFill;

    private async void Start()
    {
        try
        {
            CheckScene(MenuScene);
            CheckScene(GameplayScene);
            if (GameRoot.Instance == null)
            {
                if (gameRoot == null || gameRoot.transform.parent != null || gameRoot.transform == transform.root)
                    throw new InvalidOperationException("Bootstrap 需要独立的 GameRoot 根节点");

                gameRoot.InitManagers();
                ShowProgress(1, "正在加载存档界面");
                await gameRoot.UI.PreloadPanelAsync<SaveSlotPanel>(UIConst.SaveSlotPanel);
                if (!this) return;

                ShowProgress(2, "正在加载设置界面");
                await gameRoot.UI.PreloadPanelAsync<SettingsPanel>(UIConst.SettingsPanel);
                if (!this) return;

                gameRoot.MakePersistent();
            }

            ShowProgress(3, "正在进入主菜单");
            await SceneManager.LoadSceneAsync(MenuScene, LoadSceneMode.Single);
        }
        catch (Exception error)
        {
            if (!this) return;
            Debug.LogException(error, this);
            if (statusLabel != null)
            {
                statusLabel.fontSizeMax = statusLabel.fontSize;
                statusLabel.enableAutoSizing = true;
                statusLabel.text = "启动失败\n" + error.Message;
            }
        }
    }

    private static void CheckScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
            throw new InvalidOperationException($"构建列表中缺少场景 {sceneName}");
    }

    private void ShowProgress(int completedSteps, string status)
    {
        statusLabel.text = status;
        progressFill.fillAmount = completedSteps / 3f;
    }
}
