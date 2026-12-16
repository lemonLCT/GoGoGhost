using UnityEngine;

// 全局manager入口，统一初始化顺序
public class GameRoot : MonoBehaviour
{
    private static GameRoot instance;

    public static GameRoot Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<GameRoot>();
            }

            if (instance == null)
            {
                GameObject rootObject = new GameObject(nameof(GameRoot));
                instance = rootObject.AddComponent<GameRoot>();
            }

            return instance;
        }
        private set => instance = value;
    }

    [Header("游戏管理器")]
    [SerializeField] private GameManager gameManager;                   // 游戏状态管理器，游戏状态：菜单、游玩、暂停、结算等
    [SerializeField] private DataManager dataManager;                   // 数据id管理器，记录所有so的id和数据的字典，按类型分类
    [SerializeField] private InventoryManager inventoryManager;         // 背包管理器，负责管理玩家的背包数据和操作
    [SerializeField] private SaveManager saveManager;                   // 存档管理器，负责游戏存档的保存和加载
    [SerializeField] private UIManager UIManager;                       // UI管理器，负责管理游戏中的UI界面
    [SerializeField] private SettingsManager settingsManager;           // 系统设置管理器，负责管理游戏的系统设置
    // AudioManager音频管理器、PoolManager对象池、场景加载管理器等其他核心系统的manager也可以在这里添加和初始化

    public GameManager Game => gameManager;
    public DataManager Data => dataManager;
    public InventoryManager Inventory => inventoryManager;
    public SaveManager Save => saveManager;
    public UIManager UI => UIManager;
    public SettingsManager Settings => settingsManager;
    void Awake()
    {
        // 单例模式检测
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitManagers();
        // EnsureUIManager();

        // if (HasAllManagers())
        // {
        //     InitManagers();
        // }
    }

    // private UIManager EnsureUIManager()
    // {
    //     if (UIManager == null)
    //     {
    //         UIManager = FindAnyObjectByType<UIManager>();
    //     }

    //     if (UIManager == null)
    //     {
    //         GameObject managerObject = new GameObject(nameof(UIManager));
    //         managerObject.transform.SetParent(transform);
    //         UIManager = managerObject.AddComponent<UIManager>();
    //     }

    //     UIManager.Init();
    //     return UIManager;
    // }

    // private bool HasAllManagers()
    // {
    //     return gameManager != null
    //         && dataManager != null
    //         && inventoryManager != null
    //         && saveManager != null
    //         && UIManager != null;
    // }

    // 初始化各manager，按顺序初始化
    private void InitManagers()
    {
        Debug.Log("Initializing Game Managers...");
        // 先创建DataManager，加载静态数据
        dataManager.Init();

        // 再创建InventoryManager，确保它在DataManager之后初始化
        inventoryManager.Init(dataManager);

        
        saveManager.Init(dataManager, inventoryManager);

        settingsManager.Init(saveManager);

        UIManager.Init();

        saveManager.LoadGame();

        // 最后创建GameManager，确保它在所有其他manager之后初始化
        gameManager.Init();
    }
}
