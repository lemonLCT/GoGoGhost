using UnityEngine;

public enum WeaponKind
{
    HandGun,
    Staff
}

[CreateAssetMenu(fileName = "WeaponInfo", menuName = "GoGoGhost/Weapon Info")]
public class WeaponInfo : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string weaponName = "Weapon";
    [SerializeField] private WeaponKind weaponKind = WeaponKind.HandGun;
    [SerializeField] private Sprite icon;
    [SerializeField] private GameObject hudPrefab;

    [Header("Stats")]
    [SerializeField, Min(0f)] private float damage;
    [SerializeField] private FireMode fireMode = FireMode.SemiAuto;
    [SerializeField, Min(0)] private int cardSlotCount;
    [SerializeField, Min(0)] private int ammoCapacity;
    [SerializeField, Min(0)] private int ammoCost;
    [SerializeField, Min(0f)] private float shotsPerSecond;

    public string WeaponName => weaponName;
    public WeaponKind WeaponKind => weaponKind;
    public Sprite Icon => icon;
    public GameObject HudPrefab => hudPrefab;
    public float Damage => damage;
    public FireMode FireMode => fireMode;
    public int CardSlotCount => cardSlotCount;
    public int AmmoCapacity => ammoCapacity;
    public int AmmoCost => ammoCost;
    public float ShotsPerSecond => shotsPerSecond;
}
