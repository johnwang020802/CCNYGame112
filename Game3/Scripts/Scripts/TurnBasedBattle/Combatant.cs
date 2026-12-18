using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class Combatant : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] protected string combatantName = "Combatant";
    [SerializeField] protected int maxHP = 100;
    [SerializeField] protected int attackDamage = 15;

    [Header("Optional UI")]
    [SerializeField] protected Slider hpSlider;
    [SerializeField] protected TMP_Text hpText;

    protected int currentHP;
    protected bool isDefending;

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

    public virtual void ResetTurnState()
    {
        isDefending = false;
    }

    public virtual void Defend()
    {
        isDefending = true;
    }

    public bool IsDefending => isDefending;

    public void SetName(string newName)
    {
        if (!string.IsNullOrEmpty(newName)) combatantName = newName;
        UpdateUI();
    }

    /// <summary>Applies damage and returns how much was actually taken.</summary>
    public virtual int TakeDamage(int amount, bool ignoreDefense = false)
    {
        int finalDamage = (isDefending && !ignoreDefense) ? Mathf.RoundToInt(amount * 0.5f) : amount;
        currentHP = Mathf.Max(0, currentHP - finalDamage);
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
        currentHP = Mathf.Min(maxHP, currentHP + amount);
        UpdateUI();
    }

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
