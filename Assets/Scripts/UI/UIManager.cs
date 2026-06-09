using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UIManager : MonoBehaviour
{
    // private static UIManager instance;

    [SerializeField] private Transform uiRoot;

    private Dictionary<string, string> panelPathDict;
    private Dictionary<string, GameObject> prefabDict;
    private Dictionary<string, BasePanel> panelDict;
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
                if(GameObject.Find("Canvas"))
                {
                    uiRoot = GameObject.Find("Canvas").transform;
                }
                else
                {
                    uiRoot = new GameObject("Canvas").transform;
                }
                
            }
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
        return panel;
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

        panelPathDict = new Dictionary<string, string>()
        {
            { UIConst.PackagePanel, "Inventory/InventoryPanel" },
            { UIConst.PlayerPanel, "Player/PlayerPanel" }
        };
        Debug.Log("UIManager initialized.");
    }
}
