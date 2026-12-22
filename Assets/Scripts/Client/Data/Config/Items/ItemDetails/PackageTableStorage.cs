using System;
using System.Collections.Generic;
using UnityEngine;
// 用于创建一个list背包静态数据模板
[CreateAssetMenu(fileName = "PackageTableStorage", menuName = "GameData/PackageTableStorage")]
public class PackageTableStorage : ScriptableObject
{
    [SerializeField] private List<ItemsBase> dataList = new List<ItemsBase>();
    public List<ItemsBase> DataList => dataList;


}