using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyBase))]
public sealed class PowerExperienceReward : MonoBehaviour
{
    [SerializeField, Min(0f)] private float experience = 5f;
    [SerializeField] private Power targetPower;
    [SerializeField] private bool findPowerOnAwake = true;

    private EnemyBase enemy;

    private void Awake()
    {
        enemy = GetComponent<EnemyBase>();
        ResolveTargetPower();
    }

    private void OnEnable()
    {
        if (enemy == null)
        {
            enemy = GetComponent<EnemyBase>();
        }

        if (enemy != null)
        {
            enemy.Died += HandleEnemyDied;
        }
    }

    private void OnDisable()
    {
        if (enemy != null)
        {
            enemy.Died -= HandleEnemyDied;
        }
    }

    private void HandleEnemyDied(EnemyBase deadEnemy)
    {
        ResolveTargetPower();
        if (targetPower != null)
        {
            targetPower.AddExperience(experience);
        }
    }

    private void ResolveTargetPower()
    {
        if (targetPower != null || !findPowerOnAwake)
        {
            return;
        }

#if UNITY_2023_1_OR_NEWER
        targetPower = FindAnyObjectByType<Power>();
#else
        targetPower = FindObjectOfType<Power>();
#endif
    }
}
