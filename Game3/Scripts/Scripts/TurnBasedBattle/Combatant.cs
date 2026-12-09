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

    public virtual void TakeDamage(int amount)
    {
        int finalDamage = isDefending ? Mathf.RoundToInt(amount * 0.5f) : amount;
        currentHP = Mathf.Max(0, currentHP - finalDamage);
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