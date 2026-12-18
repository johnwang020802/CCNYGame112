using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Moves the game between the overworld and a battle.
/// Starting a battle: freezes everything, hides the player and the monster, loads
/// BattleScene on top of the overworld and moves the battle stage to where the fight began.
/// Ending a battle: unloads BattleScene, brings the overworld back and removes the monster if it lost.
/// There is only one of these (a singleton you can reach with BattleTransitionManager.Instance).
/// </summary>
public class BattleTransitionManager : MonoBehaviour
{
    public static BattleTransitionManager Instance { get; private set; }

    [Header("Overworld References")]
    [SerializeField] private GameObject overworldCamera;
    [SerializeField] private OverworldPlayerController overworldPlayer;
    [SerializeField] private string battleSceneName = "BattleScene";
    [SerializeField] private LayerMask groundLayer = ~0; // Set to your Terrain/Ground layer

    private OverworldMonster activeMonster; // the monster we're currently fighting

    void Awake()
    {
        // Singleton: keep the first one, destroy any extras
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Called by OverworldMonster when it reaches (or is touched by) the player
    public void StartBattle(OverworldMonster monster)
    {
        activeMonster = monster;
        StartCoroutine(LoadBattleRoutine());
    }

    // Called by BattleManager when the fight is over
    public void EndBattle(bool playerWon)
    {
        StartCoroutine(UnloadBattleRoutine(playerWon));
    }

    private IEnumerator LoadBattleRoutine()
    {
        // 1. Freeze all overworld entities (player + all roaming monsters)
        SetAllOverworldEntitiesFrozen(true);

        // 2. Find the midpoint between the player and monster
        Vector3 encounterCenter = (overworldPlayer.transform.position + activeMonster.transform.position) * 0.5f;

        // 3. Hide the overworld camera and the two participating overworld models
        overworldCamera.SetActive(false);
        overworldPlayer.gameObject.SetActive(false);
        activeMonster.gameObject.SetActive(false);

        // 4. Load BattleScene additively on top of the active terrain
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(battleSceneName, LoadSceneMode.Additive);
        while (!loadOp.isDone) yield return null;

        // 5. Move BattleStage to the exact encounter spot
        GameObject battleStage = GameObject.Find("BattleStage");
        if (battleStage != null)
        {
            battleStage.transform.position = encounterCenter;

            // Snap BattlePlayer and BattleEnemy to the terrain slope underneath them
            foreach (Combatant unit in battleStage.GetComponentsInChildren<Combatant>())
            {
                SnapToGround(unit.transform);
            }
        }
    }

    private IEnumerator UnloadBattleRoutine(bool playerWon)
    {
        AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(battleSceneName);
        while (!unloadOp.isDone) yield return null;

        // Restore overworld camera and player
        overworldCamera.SetActive(true);
        overworldPlayer.gameObject.SetActive(true);

        if (activeMonster != null)
        {
            if (playerWon)
            {
                // Defeated monsters are removed (MonsterSpawner may respawn a new one later)
                Destroy(activeMonster.gameObject);
            }
            else
            {
                activeMonster.gameObject.SetActive(true);
            }
        }

        // Unfreeze all remaining overworld entities
        SetAllOverworldEntitiesFrozen(false);

        // Re-lock cursor for 3D overworld camera
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        activeMonster = null;
    }

    private void SetAllOverworldEntitiesFrozen(bool frozen)
    {
        foreach (OverworldEntity entity in FindObjectsByType<OverworldEntity>(FindObjectsSortMode.None))
        {
            entity.CanMove = !frozen;
        }
    }

    // Drop a unit straight down onto whatever ground is below it
    private void SnapToGround(Transform unitTransform)
    {
        Vector3 rayOrigin = unitTransform.position + Vector3.up * 10f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 30f, groundLayer))
        {
            unitTransform.position = hit.point;
        }
    }
}
