using UnityEngine;

/// <summary>
/// A monster that wanders the overworld. It uses a small state machine:
///   Idle   -> waits a moment
///   Patrol -> walks to a random point near where it spawned
///   Chase  -> runs at the player once they come within detection range
/// Reaching the player (or the player touching it) starts a turn-based battle.
/// </summary>
[RequireComponent(typeof(Collider))]
public class OverworldMonster : OverworldEntity
{
    [Header("AI Settings")]
    [SerializeField] private float roamRadius = 6f;        // how far from its spawn point it wanders
    [SerializeField] private float idleDuration = 2f;      // seconds to stand still between walks
    [SerializeField] private float detectionRange = 10f;   // how close the player must be before it gives chase
    [SerializeField] private float encounterRange = 2f;    // how close it must get to start a battle

    private Vector3 spawnPosition;
    private StateMachine stateMachine;
    private bool battleTriggered;   // stops the battle from being started twice

    public Transform PlayerTransform { get; private set; }
    public float IdleDuration => idleDuration;
    public float DetectionRange => detectionRange;
    public float EncounterRange => encounterRange;

    // One instance of each state, created once and reused (see EnemyState.cs)
    public EnemyIdleState IdleState { get; private set; }
    public EnemyPatrolState PatrolState { get; private set; }
    public EnemyChaseState ChaseState { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        stateMachine = new StateMachine();
        IdleState = new EnemyIdleState(this, stateMachine);
        PatrolState = new EnemyPatrolState(this, stateMachine);
        ChaseState = new EnemyChaseState(this, stateMachine);
    }

    void Start()
    {
        // Remember where we started so patrols stay in this area
        spawnPosition = transform.position;

        var player = FindFirstObjectByType<OverworldPlayerController>();
        if (player != null)
        {
            PlayerTransform = player.transform;
        }

        stateMachine.Initialize(IdleState);
    }

    void Update()
    {
        // Frozen during battles, and stop thinking once a battle has been triggered
        if (!CanMove || battleTriggered) return;
        stateMachine.Update();
    }

    // Random point on the ground within roamRadius of the spawn point
    public Vector3 GetRandomPatrolPoint()
    {
        Vector2 randomCircle = Random.insideUnitCircle * roamRadius;
        return spawnPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
    }

    public bool IsPlayerInRange(float range)
    {
        if (PlayerTransform == null) return false;
        return Vector3.Distance(transform.position, PlayerTransform.position) <= range;
    }

    public override void Move(Vector3 direction)
    {
        // Smoothly turn to face the direction we're moving
        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        transform.position += direction * (moveSpeed * Time.deltaTime);
    }

    // Called when the player touches this monster (or the chase state reaches the player)
    public override void OnInteract(GameObject interactor)
    {
        if (battleTriggered) return;
        if (interactor.GetComponent<OverworldPlayerController>() == null) return; // only the player starts battles

        battleTriggered = true;
        Debug.Log($"Starting battle with {EntityName}!");

        if (BattleTransitionManager.Instance != null)
        {
            BattleTransitionManager.Instance.StartBattle(this);
        }
    }
}
