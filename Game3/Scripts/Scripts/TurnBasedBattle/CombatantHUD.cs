using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Optional health display for one combatant: shows its name, "HP/MaxHP" text and an HP bar.
/// Drag a Combatant and the UI pieces into the Inspector; any piece left empty is skipped.
/// </summary>
public class CombatantHUD : MonoBehaviour
{
    [SerializeField] private Combatant combatant; // whose health to show
    [SerializeField] private TMP_Text nameText;   // e.g. "Creep"
    [SerializeField] private TMP_Text hpText;     // e.g. "45/100"
    [SerializeField] private Slider hpSlider;     // health bar

    void Update()
    {
        if (combatant == null) return;

        if (nameText != null)
        {
            nameText.text = combatant.UnitName;
        }

        if (hpText != null)
        {
            hpText.text = $"{combatant.CurrentHP}/{combatant.MaxHP}";
        }

        if (hpSlider != null)
        {
            // Keep the bar's range in sync with max HP, then fill it to current HP
            hpSlider.maxValue = combatant.MaxHP;
            hpSlider.value = combatant.CurrentHP;
        }
    }
}
