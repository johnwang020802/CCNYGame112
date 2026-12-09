using System.Collections.Generic;
using UnityEngine;

public class PlayerWeaponInventory : MonoBehaviour
{
    public static PlayerWeaponInventory Instance { get; private set; }

    [Header("Stacking Buff")]
    [Tooltip("Extra multiplier per additional weapon collected (0.25 = +25% per stack).")]
    [SerializeField] private float bonusPerStack = 0.25f;

    private readonly Dictionary<WeaponType, int> weaponCounts = new Dictionary<WeaponType, int>();
    public int TotalWeaponsCollected { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void AddWeapon(WeaponType type)
    {
        if (!weaponCounts.ContainsKey(type))
        {
            weaponCounts[type] = 0;
        }

        weaponCounts[type]++;
        TotalWeaponsCollected++;

        Debug.Log($"Collected {type}! Total weapons: {TotalWeaponsCollected} (Special Move Multiplier: {GetStackMultiplier():0.##}x)");
    }

    public bool HasWeapon(WeaponType type)
    {
        return weaponCounts.TryGetValue(type, out int count) && count > 0;
    }

    public float GetStackMultiplier()
    {
        if (TotalWeaponsCollected <= 1) return 1f;
        return 1f + (TotalWeaponsCollected - 1) * bonusPerStack;
    }

    public int GetBuffedValue(int baseValue)
    {
        return Mathf.RoundToInt(baseValue * GetStackMultiplier());
    }
}