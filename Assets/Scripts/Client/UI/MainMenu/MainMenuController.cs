using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("UI面板引用")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private TMP_Text versionText;
    [SerializeField] private CanvasGroup fadeCanvasGroup;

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
            SceneFlow.LoadBootstrapAsync();
            return;
        }

        GameRoot.Instance.Game.EnterMainMenu();
        versionText.text = $"v{Application.version}";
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

    private void HandleStartButtonClicked()
    {
        var panel = (SaveSlotPanel)GameRoot.Instance.UI.OpenPanel(UIConst.SaveSlotPanel);
        panel.BindSlotSelected(BeginGameFromSlot);
    }

    public void BeginGameFromSlot(int slotNumber)
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        startButton.interactable = settingsButton.interactable = false;
        SceneFlow.BeginGameFromSlot(slotNumber);
        StartCoroutine(FadeAndLoadScene());
    }

    private void HandleSettingsButtonClicked()
    {
        GameRoot.Instance.UI.OpenPanel(UIConst.SettingsPanel);
    }

    private IEnumerator FadeAndLoadScene()
    {
        float elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Clamp01(elapsedTime / fadeDuration); // 计算渐变透明度
            yield return null; // 等待下一帧
        }
        fadeCanvasGroup.alpha = 1f;
        yield return SceneFlow.LoadGameplayAsync();
    }
}


