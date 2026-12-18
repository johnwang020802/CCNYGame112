using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared stats and rules for anyone fighting in a battle (the player and the enemy):
/// name, HP, attack damage, defending, taking damage and healing.
/// PlayerCombatant and EnemyCombatant build on this.
/// </summary>
public abstract class Combatant : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] protected string combatantName = "Combatant";
    [SerializeField] protected int maxHP = 100;
    [SerializeField] protected int attackDamage = 15;

    // Optional HP bar / text that this combatant updates itself (CombatantHUD is another option)
    [Header("Optional UI")]
    [SerializeField] protected Slider hpSlider;
    [SerializeField] protected TMP_Text hpText;

    protected int currentHP;
    protected bool isDefending; // true for one turn after choosing Defend: halves incoming damage

    public string UnitName => combatantName;
    public int Attack => attackDamage;
    public int AttackDamage => attackDamage;
    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => currentHP <= 0;

    protected virtual void Awake()
    {
        currentHP = maxHP;
        UpdateUI();
    }

    // Called at the start of each of this combatant's turns: defending only lasts one turn
    public virtual void ResetTurnState()
    {
        isDefending = false;
    }

    public virtual void Defend()
    {
        isDefending = true;
    }

    public bool IsDefending => isDefending;

    // Used by BattleManager to replace the placeholder name "Combatant" with a real one
    public void SetName(string newName)
    {
        if (!string.IsNullOrEmpty(newName)) combatantName = newName;
        UpdateUI();
    }

    /// <summary>Applies damage and returns how much was actually taken.</summary>
    public virtual int TakeDamage(int amount, bool ignoreDefense = false)
    {
        // Defending halves damage, unless the attack breaks guard (the enemy's Guard Breaker)
        int finalDamage = (isDefending && !ignoreDefense) ? Mathf.RoundToInt(amount * 0.5f) : amount;
        currentHP = Mathf.Max(0, currentHP - finalDamage); // never go below 0
        UpdateUI();
        return finalDamage;
    }

    /// <summary>Back to full health (used when retrying a battle).</summary>
    public virtual void ResetHP()
    {
        currentHP = maxHP;
        isDefending = false;
        UpdateUI();
    }

    public virtual void Heal(int amount)
    {
        currentHP = Mathf.Min(maxHP, currentHP + amount); // never heal above max HP
        UpdateUI();
    }

    // Refresh the optional HP bar / text (if they were assigned in the Inspector)
    protected void UpdateUI()
    {
        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHP;
            hpSlider.value = currentHP;
        }

        if (hpText != null)
        {
            hpText.text = $"{combatantName}: {currentHP}/{maxHP}";
        }
    }
}
