using UnityEngine;
using UnityEngine.UI;

public class PausePanel : BasePanel
{
    [Header("按钮引用")]
    [SerializeField] private Button continueButton;

    private void OnEnable()
    {
        continueButton.onClick.AddListener(OnContinueButtonClicked);
    }


    private void OnDisable()
    {
        continueButton.onClick.RemoveListener(OnContinueButtonClicked);
    }
    private void OnContinueButtonClicked()
    {
        // 处理继续按钮点击事件
        GameRoot.Instance.Game.Resume();
    }
    
  
}
