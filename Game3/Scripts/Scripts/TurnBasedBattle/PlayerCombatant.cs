using UnityEngine;

public class PlayerCombatant : Combatant
{
    [Header("Player Specific")]
    [SerializeField] private int healAmount = 20;

    public int HealAmount => healAmount;
}