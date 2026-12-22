using UnityEngine;

public readonly struct DamageInfo
{
    public DamageInfo(float amount, GameObject instigator)
    {
        Amount = amount;
        Instigator = instigator;
    }

    public float Amount { get; }
    public GameObject Instigator { get; }
}
