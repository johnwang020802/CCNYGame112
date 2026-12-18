using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Runs a turn-based battle in BattleScene.
///
/// Turn order: the player picks an action (Attack / Defend / Heal, or a weapon special move),
/// it plays out with animations and effects, then the enemy takes its turn. Repeat until
/// someone's HP reaches 0. Winning returns to the overworld; losing shows the death screen.
///
/// The enemy watches the player's last few actions: repeatedly Defending triggers its
/// Guard Breaker (ignores defense), repeatedly Healing triggers its Punishing Strike.
///
/// All on-screen text (HP line, current message, recent history, death screen) is built
/// in code when the battle starts, so the scene only needs a Canvas.
/// </summary>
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

    [Header("Enemy Special Moves")]
    [Tooltip("How many recent player actions the enemy watches.")]
    [SerializeField] private int actionsWatched = 3;
    [Tooltip("Defends (or heals) within the watched actions that trigger the enemy's counter.")]
    [SerializeField] private int overuseThreshold = 2;
    [SerializeField] private float guardBreakerMultiplier = 1.75f;
    [SerializeField] private float punishingStrikeMultiplier = 1.6f;

    [Header("Display Names")]
    [SerializeField] private string playerDisplayName = "Vine Monster";
    [SerializeField] private string enemyDisplayName = "Creep";

    [Header("On-Screen Messages")]
    [Tooltip("How many recent battle messages to show under the latest one.")]
    [SerializeField] private int historyLines = 3;

    private bool isPlayerTurn;   // buttons only work while this is true
    private bool battleEnded;    // stops everything once someone has won

    private readonly System.Collections.Generic.List<string> messageHistory = new System.Collections.Generic.List<string>();
    private TMP_Text historyText;

    // The player's recent choices, used by the enemy to decide on a special move
    private enum PlayerAction { Attack, Defend, Heal, Special }
    private readonly System.Collections.Generic.List<PlayerAction> recentActions = new System.Collections.Generic.List<PlayerAction>();
    private GameObject deathScreen;

    // Animation / effect helpers added to each fighter at runtime (see BattleAnimator.cs, BattleFX.cs)
    private BattleAnimator playerAnim;
    private BattleAnimator enemyAnim;
    private Camera battleCam;
    private Canvas battleCanvas;

    // Effect colours
    private static readonly Color HitWhite = new Color(1f, 0.95f, 0.75f);
    private static readonly Color ShieldBlue = new Color(0.35f, 0.7f, 1f);
    private static readonly Color HealGreen = new Color(0.4f, 1f, 0.45f);
    private static readonly Color SteelSilver = new Color(0.85f, 0.92f, 1f);
    private static readonly Color EarthOrange = new Color(1f, 0.55f, 0.15f);
    private static readonly Color ArcanePurple = new Color(0.75f, 0.35f, 1f);
    private static readonly Color RageRed = new Color(1f, 0.2f, 0.15f);
    private static readonly Color DarkRed = new Color(0.6f, 0.02f, 0.05f);
    private TMP_Text hpText;

    void Start()
    {
        // Free the mouse so the player can click the action buttons
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Replace the placeholder "Combatant" names with real ones
        if (player != null && (player.UnitName == "Combatant" || string.IsNullOrEmpty(player.UnitName))) player.SetName(playerDisplayName);
        if (enemy != null && (enemy.UnitName == "Combatant" || string.IsNullOrEmpty(enemy.UnitName))) enemy.SetName(enemyDisplayName);

        // Give both fighters their battle animations (controllers live in Resources/Battle)
        playerAnim = BattleAnimator.Attach(player, "PlayerBattle");
        enemyAnim = BattleAnimator.Attach(enemy, "EnemyBattle");
        battleCam = FindBattleCamera();

        SetUpMessageUI();
        battleCanvas = FindBattleCanvas();
        UpdateSpecialMoveButtons();
        StartCoroutine(IntroRoutine());
    }

    // Keep the HP line at the top of the screen up to date every frame
    void Update()
    {
        if (hpText != null && player != null && enemy != null)
        {
            hpText.text = $"<b>{player.UnitName}</b>  {player.CurrentHP}/{player.MaxHP} HP" +
                          $"        <b>{enemy.UnitName}</b>  {enemy.CurrentHP}/{enemy.MaxHP} HP";
        }
    }

    // Short intro: announce the enemy, show the weapon bonus, then hand the turn to the player
    private IEnumerator IntroRoutine()
    {
        if (actionButtonsPanel != null) actionButtonsPanel.SetActive(false);
        string enemyName = enemy != null ? enemy.UnitName : "An enemy";
        SetStatus($"{enemyName} appears!");
        if (enemyAnim != null) { enemyAnim.Play("Taunt"); }
        yield return new WaitForSeconds(0.2f);

        var inv = PlayerWeaponInventory.Instance;
        if (inv != null && inv.TotalWeaponsCollected > 0)
        {
            yield return new WaitForSeconds(1f);
            SetStatus($"Weapons collected: {inv.TotalWeaponsCollected}  (special moves x{inv.GetStackMultiplier():0.##})");
        }

        yield return new WaitForSeconds(1f);
        StartPlayerTurn();
    }

    // --- On-screen message UI ---

    /// <summary>Shows a message on screen (latest line big, recent lines underneath).</summary>
    private void SetStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }

        messageHistory.Insert(0, message);
        while (messageHistory.Count > historyLines + 1) messageHistory.RemoveAt(messageHistory.Count - 1);

        if (historyText != null)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 1; i < messageHistory.Count; i++) sb.AppendLine(messageHistory[i]);
            historyText.text = sb.ToString();
        }
    }

    /// <summary>
    /// Makes sure the status text is inside the battle Canvas and laid out at the top of the
    /// screen with a dark backing panel, plus an HP line and a short message history.
    /// </summary>
    private void SetUpMessageUI()
    {
        Canvas canvas = FindBattleCanvas();
        if (canvas == null) return;

        // Dark panel at the top of the screen
        var panelGO = new GameObject("BattleMessagePanel", typeof(RectTransform), typeof(Image));
        var panel = (RectTransform)panelGO.transform;
        panel.SetParent(canvas.transform, false);
        panel.anchorMin = new Vector2(0.15f, 1f);
        panel.anchorMax = new Vector2(0.85f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -15f);
        panel.sizeDelta = new Vector2(0f, 190f);
        var bg = panelGO.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.6f);
        bg.raycastTarget = false;

        var vlg = panelGO.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(20, 20, 12, 12);
        vlg.spacing = 6f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        hpText = CreateText(panel, "HPText", 24, new Color(0.85f, 0.95f, 1f), 30f);

        if (statusText == null)
        {
            statusText = CreateText(panel, "StatusText", 36, Color.white, 50f);
        }
        else
        {
            statusText.transform.SetParent(panel, false);
            statusText.gameObject.SetActive(true);
            statusText.fontSize = 36;
            statusText.color = Color.white;
            var le = statusText.GetComponent<LayoutElement>();
            if (le == null) le = statusText.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 50f;
        }
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.enableAutoSizing = true;
        statusText.fontSizeMin = 18f;
        statusText.fontSizeMax = 36f;
        statusText.textWrappingMode = TextWrappingModes.Normal;
        statusText.raycastTarget = false;
        statusText.text = "";

        historyText = CreateText(panel, "HistoryText", 20, new Color(1f, 1f, 1f, 0.6f), 70f);
        historyText.alignment = TextAlignmentOptions.Top;
    }

    private static TMP_Text CreateText(Transform parent, string name, float size, Color color, float height)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        text.richText = true;
        go.AddComponent<LayoutElement>().preferredHeight = height;
        return text;
    }

    // Only show the special move buttons for weapons the player has actually collected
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

    // Hand control to the player: reset their defend, show a warning if the enemy is about to counter
    private void StartPlayerTurn()
    {
        if (battleEnded) return;

        isPlayerTurn = true;
        player.ResetTurnState();

        string warning = GetEnemyWarning();
        SetStatus(warning != null ? $"Your turn! <color=#FFB347>{warning}</color>" : "Your turn! Choose an action.");
        if (actionButtonsPanel != null) actionButtonsPanel.SetActive(true);
    }

    // --- Standard Actions ---

    public void OnAttackClicked()
    {
        if (!CanAct()) return;
        RecordAction(PlayerAction.Attack);
        StartCoroutine(PlayerTurn(AttackMove()));
    }

    public void OnDefendClicked()
    {
        if (!CanAct()) return;
        RecordAction(PlayerAction.Defend);
        StartCoroutine(PlayerTurn(DefendMove()));
    }

    public void OnHealClicked()
    {
        if (!CanAct()) return;
        RecordAction(PlayerAction.Heal);
        StartCoroutine(PlayerTurn(HealMove()));
    }

    // The Attack / Defend / Heal buttons in BattleScene are wired to these names
    public void OnAttackButton() => OnAttackClicked();
    public void OnDefendButton() => OnDefendClicked();
    public void OnHealButton() => OnHealClicked();

    // --- Stacked Weapon Special Moves ---

    public void OnSwordSpecialClicked()
    {
        if (!CanAct()) return;
        RecordAction(PlayerAction.Special);
        StartCoroutine(PlayerTurn(BladeFlurryMove()));
    }

    public void OnAxeSpecialClicked()
    {
        if (!CanAct()) return;
        RecordAction(PlayerAction.Special);
        StartCoroutine(PlayerTurn(EarthshatterMove()));
    }

    public void OnStaffSpecialClicked()
    {
        if (!CanAct()) return;
        RecordAction(PlayerAction.Heal);
        StartCoroutine(PlayerTurn(ArcaneSurgeMove()));
    }

    // Buttons are ignored while a move is playing or after the battle is over
    private bool CanAct() => isPlayerTurn && !battleEnded;

    // Special move strength grows with the number of weapons collected
    private int Buffed(int baseValue) =>
        PlayerWeaponInventory.Instance != null ? PlayerWeaponInventory.Instance.GetBuffedValue(baseValue) : baseValue;

    // --- Turn Flow ---

    // Plays the chosen move, then either ends the battle (enemy defeated) or starts the enemy's turn
    private IEnumerator PlayerTurn(IEnumerator move)
    {
        isPlayerTurn = false;
        if (actionButtonsPanel != null) actionButtonsPanel.SetActive(false);
        MarkHomes();

        yield return StartCoroutine(move);
        yield return new WaitForSeconds(0.5f);

        if (enemy.IsDead)
        {
            yield return StartCoroutine(DeathRoutine(enemyAnim, $"{enemy.UnitName} collapses!"));
            EndBattle(true);
            yield break;
        }

        StartCoroutine(EnemyTurnRoutine());
    }

    // --- Player moves (animation + effects) ---

    private IEnumerator AttackMove()
    {
        SetStatus("You attack!");
        yield return playerAnim.LungeToward(enemyAnim.Feet, 1.7f, 0.22f);
        yield return playerAnim.PlayUntil("Attack", 0.45f);

        int taken = enemy.TakeDamage(player.AttackDamage);
        BattleFX.HitSpark(enemyAnim.Center, HitWhite);
        BattleFX.Shake(battleCam, 0.05f, 0.15f);
        ShowNumber(enemyAnim, taken.ToString(), Color.white);
        if (!enemy.IsDead) enemyAnim.Play("Hit");
        SetStatus($"You hit {enemy.UnitName} for {taken} damage!");

        yield return new WaitForSeconds(0.35f);
        yield return playerAnim.ReturnHome(0.3f);
        playerAnim.BackToIdle();
        if (!enemy.IsDead) enemyAnim.BackToIdle();
    }

    private IEnumerator DefendMove()
    {
        SetStatus("You dig in and brace yourself!");
        player.Defend();
        playerAnim.Play("Burrow");
        BattleFX.Aura(playerAnim.Center, ShieldBlue, playerAnim.Height * 0.6f, 1.4f, 2f);
        BattleFX.Shockwave(playerAnim.Feet, ShieldBlue, 0.4f);
        ShowNumber(playerAnim, "GUARD UP", ShieldBlue, 36f);
        yield return new WaitForSeconds(0.7f);
        playerAnim.Play("Rise");
        yield return new WaitForSeconds(0.6f);
        playerAnim.BackToIdle();
    }

    private IEnumerator HealMove()
    {
        SetStatus("You draw strength from the roots...");
        BattleFX.Rising(playerAnim.Feet, HealGreen, 0.8f, 1.2f, 1.5f);
        yield return playerAnim.PlayUntil("Rise", 0.5f);

        int before = player.CurrentHP;
        player.Heal(player.HealAmount);
        int healed = player.CurrentHP - before;
        BattleFX.HitSpark(playerAnim.Center, HealGreen, 0.7f);
        ShowNumber(playerAnim, $"+{healed}", HealGreen);
        SetStatus($"You healed {healed} HP!");

        yield return new WaitForSeconds(0.6f);
        playerAnim.BackToIdle();
    }

    private IEnumerator BladeFlurryMove()
    {
        SetStatus("<color=#D8E8FF>BLADE FLURRY!</color>");
        int total = Buffed(swordBaseDamage);
        int[] hits = { total / 3, total / 3, total - 2 * (total / 3) };

        yield return playerAnim.LungeToward(enemyAnim.Feet, 1.7f, 0.18f);
        playerAnim.Play("Flurry", 1.5f);

        int dealt = 0;
        float[] angles = { 30f, -30f, 0f };
        for (int i = 0; i < hits.Length; i++)
        {
            yield return new WaitForSeconds(0.2f);
            int taken = enemy.TakeDamage(hits[i]);
            dealt += taken;
            BattleFX.Slash(enemyAnim.Center + Vector3.up * (0.2f * (1 - i)), SteelSilver, angles[i]);
            BattleFX.Shake(battleCam, 0.04f, 0.1f);
            ShowNumber(enemyAnim, taken.ToString(), SteelSilver, 38f, new Vector3((i - 1) * 0.7f, i * 0.25f, 0f));
            if (!enemy.IsDead) enemyAnim.Play("Hit", 1.4f, 0.05f);
            if (enemy.IsDead) break;
        }

        SetStatus($"Blade Flurry struck 3 times for {dealt} damage!");
        yield return new WaitForSeconds(0.35f);
        yield return playerAnim.ReturnHome(0.25f);
        playerAnim.BackToIdle();
        if (!enemy.IsDead) enemyAnim.BackToIdle();
    }

    private IEnumerator EarthshatterMove()
    {
        SetStatus("<color=#FFA040>EARTHSHATTER!</color>");
        int dmg = Buffed(axeBaseDamage);

        // Wind-up: gather power
        BattleFX.Aura(playerAnim.Center, EarthOrange, playerAnim.Height * 0.55f, 0.6f, -3f);
        playerAnim.Play("Burrow", 1.2f);
        yield return new WaitForSeconds(0.55f);

        // Leap and slam
        playerAnim.Play("Attack", 1.2f);
        yield return playerAnim.LeapToward(enemyAnim.Feet, 1.9f, 0.4f, 1.6f);

        int taken = enemy.TakeDamage(dmg);
        BattleFX.Shockwave(enemyAnim.Feet, EarthOrange, 1.4f);
        BattleFX.HitSpark(enemyAnim.Center, EarthOrange, 1.4f);
        BattleFX.Shake(battleCam, 0.22f, 0.45f);
        ShowNumber(enemyAnim, taken.ToString(), EarthOrange, 58f);
        if (!enemy.IsDead) enemyAnim.Play("Hit");
        SetStatus($"Earthshatter dealt {taken} damage!");

        yield return new WaitForSeconds(0.5f);
        yield return playerAnim.ReturnHome(0.35f);
        playerAnim.BackToIdle();
        if (!enemy.IsDead) enemyAnim.BackToIdle();
    }

    private IEnumerator ArcaneSurgeMove()
    {
        SetStatus("<color=#C080FF>ARCANE SURGE!</color>");
        int amount = Buffed(staffBaseHeal);

        // Sink into the earth while arcane energy swirls in
        playerAnim.Play("Burrow");
        BattleFX.Aura(playerAnim.Center, ArcanePurple, playerAnim.Height * 0.7f, 0.9f, 6f);
        yield return new WaitForSeconds(0.8f);

        // Burst back up
        playerAnim.Play("Rise", 1.2f);
        BattleFX.MagicBurst(playerAnim.Center, ArcanePurple, 1.3f);
        BattleFX.Rising(playerAnim.Feet, new Color(1f, 0.5f, 1f), 1f, 1f, 4f);
        BattleFX.Shockwave(playerAnim.Feet, ArcanePurple, 0.6f);
        BattleFX.Shake(battleCam, 0.06f, 0.2f);

        int before = player.CurrentHP;
        player.Heal(amount);
        int healed = player.CurrentHP - before;
        ShowNumber(playerAnim, $"+{healed}", ArcanePurple, 54f);
        SetStatus($"Arcane Surge restored {healed} HP!");

        yield return new WaitForSeconds(0.8f);
        playerAnim.BackToIdle();
    }

    // --- Enemy turn ---

    private IEnumerator EnemyTurnRoutine()
    {
        enemy.ResetTurnState();
        MarkHomes();
        string enemyName = enemy.UnitName;

        int defends = CountRecent(PlayerAction.Defend);
        int heals = CountRecent(PlayerAction.Heal);

        if (defends >= overuseThreshold && defends >= heals)
        {
            // GUARD BREAKER: leap in and smash through the player's defense
            SetStatus($"{enemyName} is sick of your defending...");
            enemyAnim.Play("Taunt");
            BattleFX.Aura(enemyAnim.Center, RageRed, enemyAnim.Height * 0.6f, 0.9f, 3f);
            yield return new WaitForSeconds(0.9f);

            enemyAnim.Play("JumpIn");
            yield return enemyAnim.LeapToward(playerAnim.Feet, 1.7f, 0.45f, 1.8f);
            yield return enemyAnim.PlayUntil("Punch", 0.45f);

            int dmg = Mathf.RoundToInt(enemy.AttackDamage * guardBreakerMultiplier);
            int taken = player.TakeDamage(dmg, ignoreDefense: true);
            BattleFX.Shatter(playerAnim.Center, ShieldBlue);
            BattleFX.HitSpark(playerAnim.Center, RageRed, 1.5f);
            BattleFX.Shockwave(playerAnim.Feet, RageRed, 0.8f);
            BattleFX.Shake(battleCam, 0.25f, 0.45f);
            ShowNumber(playerAnim, taken.ToString(), RageRed, 58f);
            ShowNumber(playerAnim, "GUARD BROKEN!", ShieldBlue, 34f, new Vector3(0f, 0.6f, 0f));
            if (!player.IsDead) playerAnim.Play("Hit");
            SetStatus($"<color=#FF5A5A>GUARD BREAKER!</color> {enemyName} smashed through for {taken} damage!");
            recentActions.Clear();
        }
        else if (heals >= overuseThreshold)
        {
            // PUNISHING STRIKE: dark charge-up, then a brutal punch
            SetStatus($"{enemyName} is sick of your healing...");
            enemyAnim.Play("Taunt");
            BattleFX.Aura(enemyAnim.Center, DarkRed, enemyAnim.Height * 0.6f, 1f, -5f);
            yield return new WaitForSeconds(1f);

            yield return enemyAnim.LungeToward(playerAnim.Feet, 1.6f, 0.2f);
            yield return enemyAnim.PlayUntil("Punch", 0.45f);

            int dmg = Mathf.RoundToInt(enemy.AttackDamage * punishingStrikeMultiplier);
            int taken = player.TakeDamage(dmg);
            BattleFX.HitSpark(playerAnim.Center, DarkRed, 1.7f);
            BattleFX.Shatter(playerAnim.Center, RageRed);
            BattleFX.Shake(battleCam, 0.3f, 0.55f);
            ShowNumber(playerAnim, taken.ToString(), new Color(0.9f, 0.1f, 0.15f), 58f);
            if (!player.IsDead) playerAnim.Play("Hit");
            SetStatus($"<color=#FF5A5A>PUNISHING STRIKE!</color> {enemyName} dealt {taken} damage!");
            recentActions.Clear();
        }
        else
        {
            // Normal bite
            SetStatus($"{enemyName} attacks!");
            yield return enemyAnim.LungeToward(playerAnim.Feet, 1.6f, 0.22f);
            yield return enemyAnim.PlayUntil("Attack", 0.45f);

            bool blocked = player.IsDefending;
            int taken = player.TakeDamage(enemy.AttackDamage);
            if (blocked)
            {
                BattleFX.HitSpark(playerAnim.Center, ShieldBlue, 1f);
                BattleFX.Aura(playerAnim.Center, ShieldBlue, playerAnim.Height * 0.6f, 0.3f);
                ShowNumber(playerAnim, $"{taken} (blocked)", ShieldBlue, 40f);
            }
            else
            {
                BattleFX.HitSpark(playerAnim.Center, HitWhite);
                ShowNumber(playerAnim, taken.ToString(), new Color(1f, 0.4f, 0.35f));
            }
            BattleFX.Shake(battleCam, blocked ? 0.03f : 0.07f, 0.15f);
            if (!player.IsDead) playerAnim.Play("Hit");
            SetStatus(blocked
                ? $"{enemyName} dealt {taken} damage (blocked half)!"
                : $"{enemyName} dealt {taken} damage!");
        }

        yield return new WaitForSeconds(0.4f);
        yield return enemyAnim.ReturnHome(0.3f);
        enemyAnim.BackToIdle();
        if (!player.IsDead) playerAnim.BackToIdle();
        yield return new WaitForSeconds(0.5f);

        if (player.IsDead)
        {
            yield return StartCoroutine(DeathRoutine(playerAnim, "You collapse..."));
            EndBattle(false);
            yield break;
        }

        StartPlayerTurn();
    }

    // Death animation + dust puff for whoever just lost
    private IEnumerator DeathRoutine(BattleAnimator who, string message)
    {
        SetStatus(message);
        who.Play("Die", 1f, 0.1f);
        yield return new WaitForSeconds(0.7f);
        BattleFX.DeathDust(who.Feet, 1.2f);
        yield return new WaitForSeconds(0.8f);
    }

    // --- Helpers ---

    // Remember where both fighters stand so lunges/leaps can return to the right spot
    private void MarkHomes()
    {
        if (playerAnim != null) playerAnim.MarkHome();
        if (enemyAnim != null) enemyAnim.MarkHome();
    }

    // Floating damage / heal number above a fighter (offset is in screen-ish units: x = right, y = up)
    private void ShowNumber(BattleAnimator who, string text, Color color, float size = 46f, Vector3 offset = default)
    {
        if (who == null) return;
        Vector3 worldOffset = battleCam != null ? battleCam.transform.TransformVector(offset) : offset;
        BattleFX.FloatingText(battleCanvas, battleCam, who.Top + worldOffset, text, color, size);
    }

    private Camera FindBattleCamera()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            var c = root.GetComponentInChildren<Camera>(true);
            if (c != null) return c;
        }
        return Camera.main;
    }

    // --- Enemy counter tracking ---

    private void RecordAction(PlayerAction action)
    {
        recentActions.Add(action);
        while (recentActions.Count > actionsWatched) recentActions.RemoveAt(0);
    }

    private int CountRecent(PlayerAction action)
    {
        int n = 0;
        foreach (var a in recentActions) if (a == action) n++;
        return n;
    }

    /// <summary>Hint shown when one more Defend/Heal would trigger the enemy's special.</summary>
    private string GetEnemyWarning()
    {
        // Count what would still be watched after the next action is added
        int window = Mathf.Max(0, actionsWatched - 1);
        int start = Mathf.Max(0, recentActions.Count - window);
        int defends = 0, heals = 0;
        for (int i = start; i < recentActions.Count; i++)
        {
            if (recentActions[i] == PlayerAction.Defend) defends++;
            if (recentActions[i] == PlayerAction.Heal) heals++;
        }
        string enemyName = enemy != null ? enemy.UnitName : "The enemy";
        if (defends == overuseThreshold - 1 && defends > 0) return $"{enemyName} is watching your guard...";
        if (heals == overuseThreshold - 1 && heals > 0) return $"{enemyName} is watching your healing...";
        return null;
    }

    // Victory -> back to the overworld; defeat -> death screen with Try Again / Restart Game
    private void EndBattle(bool playerWon)
    {
        battleEnded = true;
        if (actionButtonsPanel != null) actionButtonsPanel.SetActive(false);
        if (playerWon)
        {
            SetStatus("<color=#7CFC7C>Victory!</color>");
            StartCoroutine(ReturnToOverworldRoutine(true));
        }
        else
        {
            SetStatus("<color=#FF5A5A>Defeat...</color>");
            StartCoroutine(ShowDeathScreenRoutine());
        }
    }

    // --- Death screen ---

    private IEnumerator ShowDeathScreenRoutine()
    {
        yield return new WaitForSeconds(1f);
        if (deathScreen == null) BuildDeathScreen();
        if (deathScreen == null)
        {
            // No canvas to draw on: fall back to the old behaviour
            StartCoroutine(ReturnToOverworldRoutine(false));
            yield break;
        }

        deathScreen.SetActive(true);
        deathScreen.transform.SetAsLastSibling();
        var group = deathScreen.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.8f)
        {
            group.alpha = t;
            yield return null;
        }
        group.alpha = 1f;
    }

    private void BuildDeathScreen()
    {
        Canvas canvas = FindBattleCanvas();
        if (canvas == null) return;

        deathScreen = new GameObject("DeathScreen", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        var rt = (RectTransform)deathScreen.transform;
        rt.SetParent(canvas.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        deathScreen.GetComponent<Image>().color = new Color(0.12f, 0f, 0f, 0.88f); // blocks clicks behind it

        var title = CreateText(rt, "Title", 96, new Color(0.85f, 0.1f, 0.1f), 120f);
        title.text = "<b>YOU DIED</b>";
        Place(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(900f, 130f));

        var subtitle = CreateText(rt, "Subtitle", 30, new Color(1f, 1f, 1f, 0.8f), 40f);
        subtitle.text = $"Defeated by {(enemy != null ? enemy.UnitName : "the enemy")}";
        Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900f, 50f));

        var retry = CreateButton(rt, "Try Again", OnRetryBattleClicked);
        Place((RectTransform)retry.transform, new Vector2(0.4f, 0.33f), new Vector2(260f, 64f));

        var restart = CreateButton(rt, "Restart Game", OnRestartGameClicked);
        Place((RectTransform)restart.transform, new Vector2(0.6f, 0.33f), new Vector2(260f, 64f));

        deathScreen.SetActive(false);
    }

    // "Try Again": restart this same fight at full HP
    public void OnRetryBattleClicked()
    {
        if (deathScreen != null) deathScreen.SetActive(false);
        player.ResetHP();
        enemy.ResetHP();
        if (playerAnim != null) { playerAnim.SnapHome(); playerAnim.Play("Idle", 1f, 0f); }
        if (enemyAnim != null) { enemyAnim.SnapHome(); enemyAnim.Play("Idle", 1f, 0f); }
        recentActions.Clear();
        messageHistory.Clear();
        battleEnded = false;
        StopAllCoroutines();
        StartCoroutine(IntroRoutine());
    }

    // "Restart Game": reload the first scene in Build Settings (the overworld) from scratch
    public void OnRestartGameClicked()
    {
        Time.timeScale = 1f;
        string firstScene = SceneUtility.GetScenePathByBuildIndex(0);
        SceneManager.LoadScene(string.IsNullOrEmpty(firstScene) ? "OverworldScene" : firstScene, LoadSceneMode.Single);
    }

    private Canvas FindBattleCanvas()
    {
        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            var c = root.GetComponentInChildren<Canvas>(true);
            if (c != null) return c;
        }
        return null;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 size)
    {
        var le = rt.GetComponent<LayoutElement>();
        if (le != null) le.ignoreLayout = true;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    private static Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = new Color(0.25f, 0.05f, 0.05f, 1f);
        var btn = go.GetComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(1f, 0.6f, 0.6f);
        colors.pressedColor = new Color(0.7f, 0.3f, 0.3f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        var text = CreateText(go.transform, "Label", 30, Color.white, 64f);
        var trt = text.rectTransform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        return btn;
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
