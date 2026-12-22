using UnityEngine;

[DisallowMultipleComponent]
public class PooledObject : MonoBehaviour
{
    private ObjectPoolManager owner;
    private GameObject sourcePrefab;
    private bool isInPool;

    public GameObject SourcePrefab => sourcePrefab;
    public bool IsInPool => isInPool;

    internal void Initialize(ObjectPoolManager owner, GameObject sourcePrefab)
    {
        this.owner = owner;
        this.sourcePrefab = sourcePrefab;
    }

    internal void Rent(Vector3 position, Quaternion rotation, Transform parent)
    {
        isInPool = false;
        transform.SetParent(parent, false);
        transform.SetPositionAndRotation(position, rotation);
        gameObject.SetActive(true);
        NotifyRent();
    }

    internal void ReturnToPool(Transform parent)
    {
        if (isInPool)
        {
            return;
        }

        NotifyReturn();
        isInPool = true;
        gameObject.SetActive(false);
        transform.SetParent(parent, false);
    }

    public void Release()
    {
        if (owner != null)
        {
            owner.Release(this);
            return;
        }

        gameObject.SetActive(false);
    }

    private void NotifyRent()
    {
        IPoolable[] poolables = GetComponentsInChildren<IPoolable>(true);
        for (int i = 0; i < poolables.Length; i++)
        {
            poolables[i].OnPoolRent();
        }
    }

    private void NotifyReturn()
    {
        IPoolable[] poolables = GetComponentsInChildren<IPoolable>(true);
        for (int i = 0; i < poolables.Length; i++)
        {
            poolables[i].OnPoolReturn();
        }
    }
}
