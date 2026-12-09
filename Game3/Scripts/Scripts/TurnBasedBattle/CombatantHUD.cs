using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatantHUD : MonoBehaviour
{
    [SerializeField] private Combatant combatant;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private Slider hpSlider;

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
            hpSlider.maxValue = combatant.MaxHP;
            hpSlider.value = combatant.CurrentHP;
        }
    }
}