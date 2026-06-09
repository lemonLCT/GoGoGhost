using UnityEngine;

// 数据管理器，负责把所有类型的 ScriptableObject 配置变成可查询的字典，提供查询对应静态数据
// 每种类目设置一个DataBase ScriptableObject，DataManager在游戏开始时加载这些数据，并提供接口供其他系统查询使用。
public class DataManager : MonoBehaviour
{
    [SerializeField] private ItemDatabase itemDatabase;     // 背包物品id映射

    public void Init()
    {
        itemDatabase = new ItemDatabase();
        itemDatabase.Init();
    }

    public ItemsBase GetItem(string itemID)
    {
        return itemDatabase.GetItem(itemID);
    }
}
