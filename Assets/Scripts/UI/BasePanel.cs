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

    public virtual void ClosePanel(string panelName)
    {
        isRemove = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
