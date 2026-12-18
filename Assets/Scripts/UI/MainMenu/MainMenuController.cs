using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 主菜单控制器，负责管理主菜单界面和相关交互逻辑
public class MainMenuController : MonoBehaviour
{
    [Header("UI面板引用")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingsButton;             // 设置按钮
    [SerializeField] private CanvasGroup fadeCanvasGroup;       // 渐变面板，用于过渡效果

    [Header("过渡设置")]
    [SerializeField, Min(0f)] private float fadeDuration = 0.5f;
    private bool isLoading;

    private void OnEnable()
    {
        // 在编辑器中直接运行菜单时也要经过完整的启动检查。
        if (GameRoot.Instance == null)
        {
            fadeCanvasGroup.alpha = 1f;
            startButton.interactable = settingsButton.interactable = false;
            SceneManager.LoadSceneAsync(nameof(Bootstrap), LoadSceneMode.Single);
            return;
        }

        GameRoot.Instance.Game.EnterMainMenu();
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        fadeCanvasGroup.alpha = 0f;
        startButton.interactable = settingsButton.interactable = true;
        isLoading = false;
        startButton.onClick.AddListener(HandleStartButtonClicked);
        settingsButton.onClick.AddListener(HandleSettingsButtonClicked);
    }

    private void OnDisable()
    {
        startButton.onClick.RemoveListener(HandleStartButtonClicked);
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
        startButton.interactable = settingsButton.interactable = false;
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
        yield return SceneManager.LoadSceneAsync(Bootstrap.GameplayScene, LoadSceneMode.Single);
    }
}


