using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleManager : MonoBehaviour
{
    [Header("Combatants")]
    [SerializeField] private PlayerCombatant player;
    [SerializeField] private EnemyCombatant enemy;

    [Header("UI")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject actionButtonsPanel;

    [Header("Special Move Buttons")]
    [SerializeField] private Button swordSpecialButton;
    [SerializeField] private Button axeSpecialButton;
    [SerializeField] private Button staffSpecialButton;

    [Header("Special Move Base Values")]
    [SerializeField] private int swordBaseDamage = 25;
    [SerializeField] private int axeBaseDamage = 35;
    [SerializeField] private int staffBaseHeal = 30;

    private bool isPlayerTurn;
    private bool battleEnded;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        UpdateSpecialMoveButtons();
        StartPlayerTurn();
    }

    private void UpdateSpecialMoveButtons()
    {
        var inv = PlayerWeaponInventory.Instance;
        bool hasSword = inv != null && inv.HasWeapon(WeaponType.Sword);
        bool hasAxe   = inv != null && inv.HasWeapon(WeaponType.Axe);
        bool hasStaff = inv != null && inv.HasWeapon(WeaponType.Staff);

        if (swordSpecialButton != null) swordSpecialButton.gameObject.SetActive(hasSword);
        if (axeSpecialButton != null)   axeSpecialButton.gameObject.SetActive(hasAxe);
        if (staffSpecialButton != null) staffSpecialButton.gameObject.SetActive(hasStaff);
    }

    private void StartPlayerTurn()
    {
        if (battleEnded) return;

        isPlayerTurn = true;
        player.ResetTurnState();

        if (statusText != null) statusText.text = "Your turn! Choose an action.";
        if (actionButtonsPanel != null) actionButtonsPanel.SetActive(true);
    }

    // --- Standard Actions ---

    public void OnAttackClicked()
    {
        if (!isPlayerTurn || battleEnded) return;
        StartCoroutine(ExecutePlayerAction(() =>
        {
            int dmg = player.AttackDamage;
            enemy.TakeDamage(dmg);
            if (statusText != null) statusText.text = $"You attacked for {dmg} damage!";
        }));
    }

    public void OnDefendClicked()
    {
        if (!isPlayerTurn || battleEnded) return;
        StartCoroutine(ExecutePlayerAction(() =>
        {
            player.Defend();
            if (statusText != null) statusText.text = "You brace for the next attack!";
        }));
    }

    public void OnHealClicked()
    {
        if (!isPlayerTurn || battleEnded) return;
        StartCoroutine(ExecutePlayerAction(() =>
        {
            int healAmt = player.HealAmount;
            player.Heal(healAmt);
            if (statusText != null) statusText.text = $"You healed for {healAmt} HP!";
        }));
    }

    // --- Stacked Weapon Special Moves ---

    public void OnSwordSpecialClicked()
    {
        if (!isPlayerTurn || battleEnded) return;
        StartCoroutine(ExecutePlayerAction(() =>
        {
            int damage = PlayerWeaponInventory.Instance != null
                ? PlayerWeaponInventory.Instance.GetBuffedValue(swordBaseDamage)
                : swordBaseDamage;

            enemy.TakeDamage(damage);
            if (statusText != null) statusText.text = $"Blade Flurry dealt {damage} damage!";
        }));
    }

    public void OnAxeSpecialClicked()
    {
        if (!isPlayerTurn || battleEnded) return;
        StartCoroutine(ExecutePlayerAction(() =>
        {
            int damage = PlayerWeaponInventory.Instance != null
                ? PlayerWeaponInventory.Instance.GetBuffedValue(axeBaseDamage)
                : axeBaseDamage;

            enemy.TakeDamage(damage);
            if (statusText != null) statusText.text = $"Earthshatter dealt {damage} damage!";
        }));
    }

    public void OnStaffSpecialClicked()
    {
        if (!isPlayerTurn || battleEnded) return;
        StartCoroutine(ExecutePlayerAction(() =>
        {
            int healAmount = PlayerWeaponInventory.Instance != null
                ? PlayerWeaponInventory.Instance.GetBuffedValue(staffBaseHeal)
                : staffBaseHeal;

            player.Heal(healAmount);
            if (statusText != null) statusText.text = $"Arcane Surge restored {healAmount} HP!";
        }));
    }

    // --- Turn Flow ---

    private IEnumerator ExecutePlayerAction(System.Action action)
    {
        isPlayerTurn = false;
        if (actionButtonsPanel != null) actionButtonsPanel.SetActive(false);

        action?.Invoke();
        yield return new WaitForSeconds(1.2f);

        if (enemy.IsDead)
        {
            EndBattle(true);
            yield break;
        }

        StartCoroutine(EnemyTurnRoutine());
    }

    private IEnumerator EnemyTurnRoutine()
    {
        enemy.ResetTurnState();
        if (statusText != null) statusText.text = "Enemy is attacking...";
        yield return new WaitForSeconds(0.8f);

        int dmg = enemy.AttackDamage;
        player.TakeDamage(dmg);
        if (statusText != null) statusText.text = $"Enemy dealt {dmg} damage!";
        yield return new WaitForSeconds(1.2f);

        if (player.IsDead)
        {
            EndBattle(false);
            yield break;
        }

        StartPlayerTurn();
    }

    private void EndBattle(bool playerWon)
    {
        battleEnded = true;
        if (actionButtonsPanel != null) actionButtonsPanel.SetActive(false);
        if (statusText != null) statusText.text = playerWon ? "Victory!" : "Defeat...";

        StartCoroutine(ReturnToOverworldRoutine(playerWon));
    }

    private IEnumerator ReturnToOverworldRoutine(bool playerWon)
    {
        yield return new WaitForSeconds(1.5f);

        if (BattleTransitionManager.Instance != null)
        {
            BattleTransitionManager.Instance.EndBattle(playerWon);
        }
    }
}