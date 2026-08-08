using UnityEngine;

[DisallowMultipleComponent]
public class BasePanel : MonoBehaviour
{
    [SerializeField] private bool isRemove = false;

    private string panelName;

    public bool IsRemove => isRemove;
    public string PanelName => panelName;

    public virtual void OpenPanel(string panelName)
    {
        this.panelName = panelName;
        gameObject.SetActive(true);
    }
    // 关闭面板时，默认行为是将面板对象从场景中移除并销毁。如果需要保留面板对象，可以在子类中重写此方法。
    public virtual void ClosePanel(string panelName)
    {
        isRemove = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
