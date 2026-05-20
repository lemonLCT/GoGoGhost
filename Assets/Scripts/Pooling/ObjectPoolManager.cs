using System.Collections.Generic;
using UnityEngine;

public class ObjectPoolManager : MonoBehaviour
{
    private static ObjectPoolManager instance;

    [SerializeField] private PoolConfig[] prewarmPools;

    private readonly Dictionary<GameObject, Queue<PooledObject>> pools = new Dictionary<GameObject, Queue<PooledObject>>();
    private readonly Dictionary<GameObject, bool> expandableLookup = new Dictionary<GameObject, bool>();
    private readonly Dictionary<GameObject, Transform> containerLookup = new Dictionary<GameObject, Transform>();

    public static ObjectPoolManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<ObjectPoolManager>();
            }

            if (instance == null)
            {
                GameObject poolObject = new GameObject("ObjectPoolManager");
                instance = poolObject.AddComponent<ObjectPoolManager>();
            }

            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("Multiple ObjectPoolManager instances were found. Disabling the duplicate.", this);
            enabled = false;
            return;
        }

        instance = this;
        PrewarmConfiguredPools();
    }

    public void Prewarm(GameObject prefab, int count, bool expandable = true)
    {
        Prewarm(prefab, count, transform.position, transform.rotation, expandable);
    }

    public void Prewarm(GameObject prefab, int count, Vector3 position, Quaternion rotation, bool expandable = true)
    {
        if (prefab == null || count <= 0)
        {
            return;
        }

        EnsurePool(prefab, expandable);
        Queue<PooledObject> pool = pools[prefab];
        for (int i = 0; i < count; i++)
        {
            pool.Enqueue(CreatePooledObject(prefab, position, rotation));
        }
    }

    public T Get<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent = null) where T : Component
    {
        if (prefab == null)
        {
            return null;
        }

        GameObject instanceObject = Get(prefab.gameObject, position, rotation, parent);
        return instanceObject != null ? instanceObject.GetComponent<T>() : null;
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null)
        {
            return null;
        }

        EnsurePool(prefab, true);
        Queue<PooledObject> pool = pools[prefab];
        PooledObject pooledObject = null;

        while (pool.Count > 0)
        {
            pooledObject = pool.Dequeue();
            if (pooledObject != null && pooledObject.IsInPool)
            {
                break;
            }

            pooledObject = null;
        }

        if (pooledObject == null)
        {
            if (!expandableLookup[prefab])
            {
                return null;
            }

            pooledObject = CreatePooledObject(prefab, position, rotation);
        }

        pooledObject.Rent(position, rotation, parent);
        return pooledObject.gameObject;
    }

    public void Release(PooledObject pooledObject)
    {
        if (pooledObject == null || pooledObject.SourcePrefab == null || pooledObject.IsInPool)
        {
            return;
        }

        EnsurePool(pooledObject.SourcePrefab, true);
        pooledObject.ReturnToPool(GetContainer(pooledObject.SourcePrefab));
        pools[pooledObject.SourcePrefab].Enqueue(pooledObject);
    }

    public bool TryRelease(GameObject instanceObject)
    {
        if (instanceObject == null)
        {
            return false;
        }

        PooledObject pooledObject = instanceObject.GetComponent<PooledObject>();
        if (pooledObject == null || pooledObject.SourcePrefab == null || pooledObject.IsInPool)
        {
            return false;
        }

        Release(pooledObject);
        return true;
    }

    private void PrewarmConfiguredPools()
    {
        if (prewarmPools == null)
        {
            return;
        }

        for (int i = 0; i < prewarmPools.Length; i++)
        {
            PoolConfig config = prewarmPools[i];
            if (config == null)
            {
                continue;
            }

            Prewarm(config.Prefab, config.PrewarmCount, config.Expandable);
        }
    }

    private void EnsurePool(GameObject prefab, bool expandable)
    {
        if (pools.ContainsKey(prefab))
        {
            return;
        }

        pools.Add(prefab, new Queue<PooledObject>());
        expandableLookup.Add(prefab, expandable);
        containerLookup.Add(prefab, CreateContainer(prefab));
    }

    private PooledObject CreatePooledObject(GameObject prefab)
    {
        return CreatePooledObject(prefab, GetContainer(prefab).position, GetContainer(prefab).rotation);
    }

    private PooledObject CreatePooledObject(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        GameObject instanceObject = Instantiate(prefab, position, rotation, GetContainer(prefab));
        PooledObject pooledObject = instanceObject.GetComponent<PooledObject>();
        if (pooledObject == null)
        {
            pooledObject = instanceObject.AddComponent<PooledObject>();
        }

        pooledObject.Initialize(this, prefab);
        pooledObject.ReturnToPool(GetContainer(prefab));
        return pooledObject;
    }

    private Transform GetContainer(GameObject prefab)
    {
        if (!containerLookup.TryGetValue(prefab, out Transform container) || container == null)
        {
            container = CreateContainer(prefab);
            containerLookup[prefab] = container;
        }

        return container;
    }

    private Transform CreateContainer(GameObject prefab)
    {
        GameObject containerObject = new GameObject($"{prefab.name} Pool");
        containerObject.transform.SetParent(transform, false);
        return containerObject.transform;
    }
}
