using UnityEngine;

// 负责一局 游戏 内部流程的管理，包含关卡生成、敌人生成、玩家状态管理等核心游戏逻辑。
public class RunManager : MonoBehaviour
{
    [Header("单局引用")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private EnemySpawner enemySpawner;

    private GameManager gameManager;
    private bool isRunEnded;

    private void Awake()
    {
        gameManager = GameRoot.Instance.Game;
    }

    private void OnEnable()
    {
        playerController.Died += HandlePlayerDied;
        enemySpawner.AllWavesCompleted += HandleAllWavesCompleted;
    }

    private void OnDisable()
    {
        playerController.Died -= HandlePlayerDied;
        enemySpawner.AllWavesCompleted -= HandleAllWavesCompleted;
    }
    private void Start()
    {
        GameRoot.Instance.Game.StartPlaying();
    }

    // 处理所有波次的敌人都被消灭后的事件，触发游戏胜利逻辑。
    private void HandleAllWavesCompleted()
    {
        FinishRun(GameResult.Victory);
    }

    // 处理玩家死亡事件，结束当前游戏并触发游戏结束事件。
    private void HandlePlayerDied(PlayerController deadPlayer)
    {
        FinishRun(GameResult.Defeat);
    }
    // 结束当前游戏，触发游戏结束事件，并防止重复结束。
    private void FinishRun(GameResult result)
    {
        if (isRunEnded)
        {
            return;
        }

        isRunEnded = true;
        gameManager.EndGame(result);
    }
}