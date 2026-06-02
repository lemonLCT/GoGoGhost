using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PackageTableStorage", menuName = "GoGoGhost/PackageTableStorage")]
public class PackageTableStorage : ScriptableObject
{
    [SerializeField] private List<ItemsBase> dataList = new List<ItemsBase>();
    public List<ItemsBase> DataList => dataList;


}