using System;
using UnityEngine;

public class GameRoot : MonoBehaviour
{
    public static GameRoot Instance { get; private set; }

    [Header("游戏管理器")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private DataManager dataManager;
    [SerializeField] private InventoryManager inventoryManager;
    [SerializeField] private SaveManager saveManager;
    [SerializeField] private UIManager UIManager;
    [SerializeField] private SettingsManager settingsManager;

    public GameManager Game => gameManager;
    public DataManager Data => dataManager;
    public InventoryManager Inventory => inventoryManager;
    public SaveManager Save => saveManager;
    public UIManager UI => UIManager;
    public SettingsManager Settings => settingsManager;

    internal void InitManagers()
    {
        RequireManager(gameManager, nameof(gameManager));
        RequireManager(dataManager, nameof(dataManager));
        RequireManager(inventoryManager, nameof(inventoryManager));
        RequireManager(saveManager, nameof(saveManager));
        RequireManager(settingsManager, nameof(settingsManager));
        RequireManager(UIManager, nameof(UIManager));

        gameManager.Init();
        dataManager.InitForStartup();
        inventoryManager.Init(dataManager);
        saveManager.Init(dataManager, inventoryManager);
        settingsManager.Init(saveManager);
        UIManager.Init(PanelRegistry.CreatePanelPaths());
    }

    private void RequireManager(Component manager, string field)
    {
        if (manager == null || !manager.transform.IsChildOf(transform))
            throw new InvalidOperationException($"GameRoot.{field} 必须绑定到常驻根节点下的管理器");
    }

    // 资源检查通过后才公开实例，避免其他场景拿到只初始化了一半的管理器。
    internal void MakePersistent()
    {
        DontDestroyOnLoad(gameObject);
        Instance = this;
        AudioManager.Starting += InitSceneAudio;
    }

    private void InitSceneAudio(AudioManager audio)
    {
        audio.Init(settingsManager);
    }

    private void OnDestroy()
    {
        AudioManager.Starting -= InitSceneAudio;
        if (Instance == this)
            Instance = null;
    }
}
