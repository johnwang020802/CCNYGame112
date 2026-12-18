using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Remembers which weapons the player has collected and how many in total.
/// Owning a weapon type unlocks its special move in battle, and every extra weapon
/// collected makes special moves stronger (the "stack multiplier").
/// Reach it from anywhere with PlayerWeaponInventory.Instance.
/// </summary>
public class PlayerWeaponInventory : MonoBehaviour
{
    public static PlayerWeaponInventory Instance { get; private set; }

    [Header("Stacking Buff")]
    [Tooltip("Extra multiplier per additional weapon collected (0.25 = +25% per stack).")]
    [SerializeField] private float bonusPerStack = 0.25f;

    // How many of each weapon type have been picked up
    private readonly Dictionary<WeaponType, int> weaponCounts = new Dictionary<WeaponType, int>();
    public int TotalWeaponsCollected { get; private set; }

    void Awake()
    {
        // Singleton: keep the first one, destroy any extras
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Called by WeaponPickup when the player grabs a weapon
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

    // Used by BattleManager to decide which special-move buttons to show
    public bool HasWeapon(WeaponType type)
    {
        return weaponCounts.TryGetValue(type, out int count) && count > 0;
    }

    // 1 weapon = x1, 2 weapons = x1.25, 3 weapons = x1.5, ... (with the default bonus)
    public float GetStackMultiplier()
    {
        if (TotalWeaponsCollected <= 1) return 1f;
        return 1f + (TotalWeaponsCollected - 1) * bonusPerStack;
    }

    // Apply the multiplier to a special move's base damage or heal
    public int GetBuffedValue(int baseValue)
    {
        return Mathf.RoundToInt(baseValue * GetStackMultiplier());
    }
}
