using UnityEngine;

[System.Serializable]
public class PoolConfig
{
    [SerializeField] private GameObject prefab;
    [SerializeField, Min(0)] private int prewarmCount;
    [SerializeField] private bool expandable = true;

    public GameObject Prefab => prefab;
    public int PrewarmCount => prewarmCount;
    public bool Expandable => expandable;
}
