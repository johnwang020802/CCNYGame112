using UnityEngine;

/// <summary>
/// The enemy side of a battle. All of its stats (name, HP, attack damage) and behaviour
/// come from Combatant; the enemy's turn logic and special moves live in BattleManager.
/// This class exists so the BattleManager can tell the two sides apart.
/// </summary>
public class EnemyCombatant : Combatant
{
}
