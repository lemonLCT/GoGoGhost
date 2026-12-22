using UnityEngine;

public class RunManager : MonoBehaviour
{
    [Header("单局引用")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerWeaponController playerWeaponController;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private Power power;

    private GameManager gameManager;
    private SaveManager saveManager;
    private RunCheckpointService checkpoints;
    private bool isRunEnded;
    private bool hasPendingResult;
    private GameResult pendingResult;
    private int pendingNextWave;

    private void Awake()
    {
        GameRoot root = GameRoot.Instance;
        gameManager = root.Game;
        saveManager = root.Save;

        if (power == null)
        {
            power = playerController.GetComponent<Power>();
        }

        if (playerWeaponController == null)
        {
            playerWeaponController = playerController.GetComponent<PlayerWeaponController>();
        }

        checkpoints = new RunCheckpointService(
            root.Inventory, playerController, power, playerWeaponController, root.Data);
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
            checkpoints.Restore(runData);
        }
        else
        {
            checkpoints.ResetForNewRun();
            saveManager.SaveCheckpoint(checkpoints.Capture(startingWave));
        }

        gameManager.StartPlaying();

        if (restored)
        {
            saveManager.SaveCheckpoint(checkpoints.Capture(startingWave, runData.PlayerLevel));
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

    private void HandlePlayerDied(PlayerController deadPlayer)
    {
        FinishRun(GameResult.Defeat);
    }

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
        saveManager.SaveCheckpoint(checkpoints.Capture(nextWave));
        enemySpawner.BeginNextWave();
    }
}
