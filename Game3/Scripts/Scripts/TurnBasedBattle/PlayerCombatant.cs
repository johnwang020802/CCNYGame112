using UnityEngine;

/// <summary>
/// The player's side of a battle. Adds a heal amount on top of the shared Combatant stats.
/// </summary>
public class PlayerCombatant : Combatant
{
    [Header("Player Specific")]
    [SerializeField] private int healAmount = 20; // HP restored by the basic Heal action

    public int HealAmount => healAmount;
}
