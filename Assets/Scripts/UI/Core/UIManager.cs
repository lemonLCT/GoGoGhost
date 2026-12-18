using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed partial class UIManager : MonoBehaviour
{
    // private static UIManager instance;

    [SerializeField] private Transform uiRoot;

    private Dictionary<string, string> panelPathDict;
    private Dictionary<string, GameObject> prefabDict;
    private Dictionary<string, BasePanel> panelDict;
    private Dictionary<string, int> panelClosedFrameDict;
    // private bool initialized;

    // public static UIManager Instance
    // {
    //     get
    //     {
    //         if (instance == null)
    //         {
    //             instance = FindAnyObjectByType<UIManager>();
    //         }

    //         if (instance == null)
    //         {
    //             GameObject managerObject = new GameObject(nameof(UIManager));
    //             instance = managerObject.AddComponent<UIManager>();
    //         }

    //         return instance;
    //     }
    // }

    public Transform UIRoot
    {
        get
        {
            if(uiRoot == null)
            {
                uiRoot = ResolveCanvasRoot().transform;
            }
            ConfigureCanvasRoot(uiRoot);
            return uiRoot;
        }
    }

    private void Awake()
    {
        // if (instance != null && instance != this)
        // {
        //     Destroy(gameObject);
        //     return;
        // }

        // instance = this;
        // InitDicts();
    }

    private void OnDestroy()
    {
        // if (instance == this)
        // {
        //     instance = null;
        // }
    }

    public BasePanel OpenPanel(string panelName)
    {

        if (panelDict.TryGetValue(panelName, out BasePanel cachedPanel))
        {
            if (cachedPanel != null)
            {
                Debug.Log($"{panelName} 界面已打开", this);
                cachedPanel.OpenPanel(panelName);
                return cachedPanel;
            }

            panelDict.Remove(panelName);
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
            if (panelPrefab == null)
            {
                Debug.LogWarning($"{panelName} 预制体不存在，路径配置：Prefabs/Panel/{path}", this);
                return null;
            }
            else
            {
                prefabDict.Add(panelName, panelPrefab);
            }
        }

        GameObject panelObject = Instantiate(panelPrefab, UIRoot, false);
        BasePanel panel = panelObject.GetComponent<BasePanel>();
        if (panel == null)
        {
            Debug.LogWarning($"{panelName} 预制体缺少 BasePanel 组件", panelObject);
            return null;
        }

        panelDict.Add(panelName, panel);
        panel.OpenPanel(panelName);// 首次也要直接打开
        return panel;
    }

    public bool IsPanelOpen(string panelName)
    {
        return panelDict.TryGetValue(panelName, out BasePanel panel)
            && panel != null
            && panel.gameObject.activeInHierarchy;
    }

    public bool WasPanelClosedThisFrame(string panelName)
    {
        return panelClosedFrameDict.TryGetValue(panelName, out int closedFrame)
            && closedFrame == Time.frameCount;
    }

    public bool ClosePanel(string panelName)
    {

        if (!panelDict.TryGetValue(panelName, out BasePanel panel) || panel == null)
        {
            Debug.LogWarning($"{panelName} 界面未打开，无法关闭", this);
            Debug.LogWarning($"当前打开的界面：{string.Join(", ", panelDict.Keys)}", this);
            return false;
        }

        panel.ClosePanel(panelName);
        panelClosedFrameDict[panelName] = Time.frameCount;

        if (panel.IsRemove)
        {
            panelDict.Remove(panelName);
        }

        return true;
    }

    public void Init()
    {
        prefabDict = new Dictionary<string, GameObject>();
        panelDict = new Dictionary<string, BasePanel>();
        panelClosedFrameDict = new Dictionary<string, int>();

        panelPathDict = CreatePanelPaths();
        ConfigureCanvasRoot(UIRoot);
        Debug.Log("UIManager initialized.");
    }

    // 未生成过面板时，编译器会移除这次调用。生成器只维护独立的分部类文件。
    static partial void RegisterGeneratedPanels(Dictionary<string, string> paths);

    public static Dictionary<string, string> CreatePanelPaths()
    {
        var paths = new Dictionary<string, string>()
        {
            { UIConst.InventoryPanel, "Inventory/InventoryPanel" },
            { UIConst.PlayerPanel, "Player/PlayerPanel" },
            { UIConst.PausePanel, "Pause/PausePanel" },
            { UIConst.PowerUpgradePanel, "PowerUpgrade/PowerUpgradePanel" },
            { UIConst.DefeatPanel, "GameResult/DefeatPanel" },
            { UIConst.VictoryPanel, "GameResult/VictoryPanel" },
            { UIConst.SettingsPanel, "Settings/SettingsPanel" },
            { UIConst.SaveSlotPanel, "SaveSlot/SaveSlotPanel" }
        };
        RegisterGeneratedPanels(paths);
        return paths;
    }

    private Canvas ResolveCanvasRoot()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null)
        {
            canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        }

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = canvasObject.AddComponent<Canvas>();
        }

        return canvas;
    }
    // 确保 UIManager 使用的 UI 根对象具备完整、统一的 Canvas 配置
    private void ConfigureCanvasRoot(Transform root)
    {
        Canvas canvas = root.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = root.gameObject.AddComponent<Canvas>();
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            scaler = root.gameObject.AddComponent<CanvasScaler>();
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        if (root.GetComponent<GraphicRaycaster>() == null)
        {
            root.gameObject.AddComponent<GraphicRaycaster>();
        }

        RectTransform rectTransform = root as RectTransform;
        if (rectTransform != null)
        {
            rectTransform.localScale = Vector3.one;
        }
    }
}
