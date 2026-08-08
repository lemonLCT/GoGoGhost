using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;


public class EnemySpawner : MonoBehaviour
{
    [Header("Spawn")]
    [SerializeField] private EnemyBase enemyPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField, Min(1)] private int enemiesPerWave = 10;
    [SerializeField, Min(0f)] private float nextWaveDelay = 5f;
    [SerializeField, Min(0f)] private float spawnScatterRadius = 2f;
    [SerializeField, Min(0.1f)] private float navMeshSampleDistance = 20f;
    [SerializeField, Min(1)] private int navMeshSampleAttempts = 12;

    [SerializeField, Min(1)] private int totalWaves = 3;    // 总波数，默认设置为 3 波敌人。

    [Header("局内升级")]
    [SerializeField, Min(0f)] private float experiencePerEnemy;

    private readonly List<EnemyBase> currentWaveEnemies = new List<EnemyBase>();
    private Coroutine spawnRoutine;

    // 事件：当所有波次的敌人都被消灭后触发，通知其他系统可以进行下一步操作。
    public event System.Action AllWavesCompleted;
    private bool allWavesCompletedRaised;       // 保证事件每局只广播一次

    private void Start()
    {
        allWavesCompletedRaised = false;    // 重置事件触发标志，确保每局游戏只触发一次 AllWavesCompleted 事件。

        if (enemyPrefab != null)
        {
            Transform spawnPoint = GetRandomSpawnPoint();
            Vector3 prewarmPosition = GetNavMeshSpawnPosition(spawnPoint);
            ObjectPoolManager.Instance.Prewarm(enemyPrefab.gameObject, enemiesPerWave, prewarmPosition, spawnPoint.rotation);
        }

        spawnRoutine = StartCoroutine(SpawnWavesRoutine());
    }

    private void OnDisable()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
    }

    private void OnValidate()
    {
        enemiesPerWave = Mathf.Max(1, enemiesPerWave);
        nextWaveDelay = Mathf.Max(0f, nextWaveDelay);
        spawnScatterRadius = Mathf.Max(0f, spawnScatterRadius);
        navMeshSampleDistance = Mathf.Max(0.1f, navMeshSampleDistance);
        navMeshSampleAttempts = Mathf.Max(1, navMeshSampleAttempts);

        totalWaves = Mathf.Max(1, totalWaves);
        experiencePerEnemy = Mathf.Max(0f, experiencePerEnemy);
    }

    private IEnumerator SpawnWavesRoutine()
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning($"{name} cannot spawn enemies because enemyPrefab is not assigned.", this);
            yield break;
        }

        // while (true)
        // {
        //     SpawnWave();

        //     yield return new WaitUntil(IsCurrentWaveFinished);

        //     if (nextWaveDelay > 0f)
        //     {
        //         yield return new WaitForSeconds(nextWaveDelay);
        //     }
        // }
        // 改为按总波数生成敌人，并在完成所有波次后触发 AllWavesCompleted 事件。
        for (int wave = 1; wave <= totalWaves; wave++)
        {
            SpawnWave();

            yield return new WaitUntil(IsCurrentWaveFinished);

            if (wave < totalWaves && nextWaveDelay > 0f)
            {
                yield return new WaitForSeconds(nextWaveDelay);
            }
        }
        CompleteAllWaves();
    }
    private void CompleteAllWaves()
    {
        if (allWavesCompletedRaised)
        {
            return;
        }

        allWavesCompletedRaised = true;
        AllWavesCompleted?.Invoke();
    }

    private void SpawnWave()
    {
        currentWaveEnemies.Clear();

        for (int i = 0; i < enemiesPerWave; i++)
        {
            Transform spawnPoint = GetRandomSpawnPoint();
            Vector3 spawnPosition = GetNavMeshSpawnPosition(spawnPoint);
            EnemyBase enemy = ObjectPoolManager.Instance.Get(enemyPrefab, spawnPosition, spawnPoint.rotation);
            if (enemy == null)
            {
                continue;
            }

            WarpEnemyAgentToSpawnPosition(enemy, spawnPosition);
            ConfigureExperienceReward(enemy);
            currentWaveEnemies.Add(enemy);
        }
    }

    private Transform GetRandomSpawnPoint()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            return transform;
        }

        Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Length)];
        return spawnPoint != null ? spawnPoint : transform;
    }

    private Vector3 GetNavMeshSpawnPosition(Transform spawnPoint)
    {
        Vector3 origin = spawnPoint.position;

        for (int i = 0; i < navMeshSampleAttempts; i++)
        {
            bool sampleOrigin = spawnScatterRadius <= 0f || i == navMeshSampleAttempts - 1;
            Vector2 offset = sampleOrigin
                ? Vector2.zero
                : Random.insideUnitCircle * spawnScatterRadius;

            Vector3 candidate = origin + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }

        Debug.LogWarning($"{name} could not find a NavMesh position near {spawnPoint.name}. Spawning at the raw spawn point.", spawnPoint);
        return origin;
    }

    private void WarpEnemyAgentToSpawnPosition(EnemyBase enemy, Vector3 spawnPosition)
    {
        if (enemy == null || !enemy.TryGetComponent(out NavMeshAgent agent) || !agent.enabled)
        {
            return;
        }

        if (agent.Warp(spawnPosition))
        {
            agent.isStopped = false;
        }
    }

    private void ConfigureExperienceReward(EnemyBase enemy)
    {
        if (experiencePerEnemy <= 0f)
        {
            return;
        }

        PowerExperienceReward reward = enemy.GetComponent<PowerExperienceReward>();
        if (reward == null)
        {
            reward = enemy.gameObject.AddComponent<PowerExperienceReward>();
        }

        reward.SetExperience(experiencePerEnemy);
    }

    private bool IsCurrentWaveFinished()
    {
        for (int i = 0; i < currentWaveEnemies.Count; i++)
        {
            EnemyBase enemy = currentWaveEnemies[i];
            if (enemy != null && enemy.gameObject.activeInHierarchy && enemy.IsAlive)
            {
                return false;
            }
        }

        return true;
    }
}
