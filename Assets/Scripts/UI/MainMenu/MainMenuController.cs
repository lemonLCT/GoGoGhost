using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 主菜单控制器，负责管理主菜单界面和相关交互逻辑
public class MainMenuController : MonoBehaviour
{
    [Header("UI面板引用")]
    [SerializeField] private Button startButton;                // 主菜单面板
    [SerializeField] private Button settingsButton;             // 设置按钮
    [SerializeField] private CanvasGroup fadeCanvasGroup;       // 渐变面板，用于过渡效果

    [Header("过渡设置")]
    [SerializeField, Min(0f)] private float fadeDuration = 0.5f;
    private bool isLoading;
    // 进入主菜单加载
    private void OnEnable()
    {
        Cursor.visible = true; // 显示鼠标光标
        Cursor.lockState = CursorLockMode.None; // 解锁鼠标光标

        fadeCanvasGroup.alpha = 0f; // 设置渐变面板初始透明度为0
        startButton.interactable = true;
        isLoading = false;
        startButton.onClick.AddListener(HandleStartButtonClicked);          // 订阅开始按钮点击
        settingsButton.onClick.AddListener(HandleSettingsButtonClicked);    // 订阅设置按钮点击
    }
    private void OnDisable()
    {
        startButton.onClick.RemoveListener(HandleStartButtonClicked); // 取消订阅开始按钮点击
        settingsButton.onClick.RemoveListener(HandleSettingsButtonClicked);
    }

    // 开始按钮点击事件处理
    private void HandleStartButtonClicked()
    {
        GameRoot.Instance.UI.OpenPanel(UIConst.SaveSlotPanel);
    }

    public void BeginGameFromSlot(int slotNumber)
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        startButton.interactable = false;
        GameRoot.Instance.Save.SelectSlot(slotNumber);
        GameRoot.Instance.UI.ClosePanel(UIConst.SaveSlotPanel);
        GameRoot.Instance.Game.BeginLoading();
        StartCoroutine(FadeAndLoadScene());
    }
    // 设置按钮点击事件处理
    private void HandleSettingsButtonClicked()
    {
        GameRoot.Instance.UI.OpenPanel(UIConst.SettingsPanel);
    }

    // 渐变过渡并加载游戏场景
    private IEnumerator FadeAndLoadScene()
    {
        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Clamp01(elapsedTime / fadeDuration); // 计算渐变透明度
            yield return null; // 等待下一帧
        }
        fadeCanvasGroup.alpha = 1f; // 确保最终透明度为1
        SceneManager.LoadScene("Scene_Demo"); // 加载游戏场景
    }
}


