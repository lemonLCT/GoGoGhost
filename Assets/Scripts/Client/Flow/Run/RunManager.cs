using UnityEngine;

// 负责一局 游戏 内部流程的管理，包含关卡生成、敌人生成、玩家状态管理等核心游戏逻辑。
public class RunManager : MonoBehaviour
{
    [Header("单局引用")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerWeaponController playerWeaponController;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private Power power;

    private GameManager gameManager;
    private SaveManager saveManager;
    private InventoryManager inventoryManager;
    private bool isRunEnded;
    private bool hasPendingResult;
    private GameResult pendingResult;
    private int pendingNextWave;

    private void Awake()
    {
        gameManager = GameRoot.Instance.Game;
        saveManager = GameRoot.Instance.Save;
        inventoryManager = GameRoot.Instance.Inventory;

        if (power == null)
        {
            power = playerController.GetComponent<Power>();
        }

        if (playerWeaponController == null)
        {
            playerWeaponController = playerController.GetComponent<PlayerWeaponController>();
        }
    }

    private void OnEnable()
    {
        playerController.Died += HandlePlayerDied;
        enemySpawner.WaveCompleted += HandleWaveCompleted;
        gameManager.OnGameStateChanged += HandleGameStateChanged;
    }

    private void OnDisable()
    {
        playerController.Died -= HandlePlayerDied;
        enemySpawner.WaveCompleted -= HandleWaveCompleted;
        gameManager.OnGameStateChanged -= HandleGameStateChanged;
    }
    private void Start()
    {
        bool restored = saveManager.TryLoadActiveRun(out RunSaveData runData);
        int startingWave = restored ? runData.NextWave : 1;

        if (restored)
        {
            inventoryManager.RestoreSaveData(runData.Inventory);
            power.RestoreSaveData(runData.Power);
            playerController.RestoreSaveData(runData.Player);
            playerWeaponController.RestoreSaveData(runData.Weapon, GameRoot.Instance.Data);
        }
        else
        {
            inventoryManager.ResetToDefaultInventory();
            power.ResetRunProgress();
            saveManager.SaveCheckpoint(CreateCheckpoint(startingWave, GetPlayerLevel()));
        }

        gameManager.StartPlaying();

        if (restored)
        {
            saveManager.SaveCheckpoint(CreateCheckpoint(startingWave, runData.PlayerLevel));
        }

        enemySpawner.BeginRun(startingWave);
    }

    private void HandleWaveCompleted(int completedWave)
    {
        if (completedWave >= enemySpawner.TotalWaves)
        {
            FinishRun(GameResult.Victory);
            return;
        }

        pendingNextWave = completedWave + 1;
        SaveCheckpointAndBeginNextWave();
    }

    // 处理玩家死亡事件，结束当前游戏并触发游戏结束事件。
    private void HandlePlayerDied(PlayerController deadPlayer)
    {
        FinishRun(GameResult.Defeat);
    }
    // 结束当前游戏，触发游戏结束事件，并防止重复结束。
    private void FinishRun(GameResult result)
    {
        if (isRunEnded || hasPendingResult)
        {
            return;
        }

        if (gameManager.CurrentState == GameState.ChoosingUpgrade)
        {
            pendingResult = result;
            hasPendingResult = true;
            return;
        }

        CompleteRun(result);
    }

    private void HandleGameStateChanged(GameState state)
    {
        if (state != GameState.Playing || isRunEnded)
        {
            return;
        }

        if (hasPendingResult)
        {
            GameResult result = pendingResult;
            hasPendingResult = false;
            CompleteRun(result);
            return;
        }

        SaveCheckpointAndBeginNextWave();
    }

    private void CompleteRun(GameResult result)
    {
        isRunEnded = true;
        saveManager.ClearActiveRun();
        gameManager.EndGame(result);
    }

    private void SaveCheckpointAndBeginNextWave()
    {
        if (pendingNextWave <= 0 || gameManager.CurrentState != GameState.Playing)
        {
            return;
        }

        int nextWave = pendingNextWave;
        pendingNextWave = 0;
        saveManager.SaveCheckpoint(CreateCheckpoint(nextWave, GetPlayerLevel()));
        enemySpawner.BeginNextWave();
    }

    private RunSaveData CreateCheckpoint(int nextWave, int playerLevel)
    {
        return new RunSaveData(
            nextWave,
            playerLevel,
            inventoryManager.CaptureSaveData(),
            playerController.CaptureSaveData(),
            power.CaptureSaveData(),
            playerWeaponController.CaptureSaveData());
    }

    private int GetPlayerLevel()
    {
        return power != null ? power.Level : 1;
    }
}
