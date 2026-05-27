using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UIManager : MonoBehaviour
{
    private static UIManager instance;

    [SerializeField] private Transform uiRoot;

    private Dictionary<string, string> panelPathDict;
    private Dictionary<string, GameObject> prefabDict;
    private Dictionary<string, BasePanel> panelDict;

    public static UIManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<UIManager>();
            }

            if (instance == null)
            {
                GameObject managerObject = new GameObject(nameof(UIManager));
                instance = managerObject.AddComponent<UIManager>();
            }

            return instance;
        }
    }

    public Transform UIRoot
    {
        get
        {
            if (uiRoot != null)
            {
                return uiRoot;
            }

            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }

            uiRoot = canvas.transform;
            return uiRoot;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        InitDicts();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public BasePanel OpenPanel(string panelName)
    {
        if (panelDict.TryGetValue(panelName, out BasePanel cachedPanel) && cachedPanel != null)
        {
            Debug.Log($"{panelName} 界面已打开", this);
            cachedPanel.OpenPanel(panelName);
            return cachedPanel;
        }

        if (!panelPathDict.TryGetValue(panelName, out string path))
        {
            Debug.LogWarning($"{panelName} 不存在，或路径配置不正确", this);
            return null;
        }

        if (!prefabDict.TryGetValue(panelName, out GameObject panelPrefab) || panelPrefab == null)
        {
            string prefabRealPath = "Prefabs/Panel/" + path;
            panelPrefab = Resources.Load<GameObject>(prefabRealPath);
            prefabDict.Add(panelName, panelPrefab);
        }

        GameObject panelObject = Instantiate(panelPrefab, UIRoot, false);
        BasePanel panel = panelObject.GetComponent<BasePanel>();
        panelDict.Add(panelName, panel);
        return panel;
    }

    public bool ClosePanel(string panelName)
    {
        if (!panelDict.TryGetValue(panelName, out BasePanel panel) || panel == null)
        {
            Debug.LogWarning($"{panelName} 界面未打开，无法关闭", this);
            return false;
        }

        panel.ClosePanel(panelName);

        if (panelDict.ContainsKey(panelName) && panelDict[panelName] != null)
        {
            panelDict.Remove(panelName);
        }

        return true;
    }

    private void InitDicts()
    {
        prefabDict = new Dictionary<string, GameObject>();
        panelDict = new Dictionary<string, BasePanel>();

        panelPathDict = new Dictionary<string, string>()
        {
            { UIConst.PackagePanel, UIConst.PackagePanelPath }
        };
    }
}
