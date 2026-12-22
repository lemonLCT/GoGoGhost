using UnityEngine;



// 当敌人死亡时，为玩家的技能提供经验值奖励
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyBase))]
public sealed class PowerExperienceReward : MonoBehaviour
{
    [SerializeField, Min(0f)] private float experience = 10f;

    private EnemyBase enemy;

    private void Awake()
    {
        enemy = GetComponent<EnemyBase>();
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
        GameObject instigator = deadEnemy.LastDamageInstigator;
        Power targetPower = instigator != null ? instigator.GetComponentInParent<Power>() : null;
        if (targetPower != null)
        {
            targetPower.AddExperience(experience);
        }
    }

    public void SetExperience(float amount)
    {
        experience = Mathf.Max(0f, amount);
    }
}
