using UnityEngine;

// 负责一局 游戏 内部流程的管理，包含关卡生成、敌人生成、玩家状态管理等核心游戏逻辑。
public class RunManager : MonoBehaviour
{
    private void Start()
    {
        GameRoot.Instance.Game.StartPlaying();
    }
}