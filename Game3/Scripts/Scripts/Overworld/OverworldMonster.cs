using UnityEngine;

[RequireComponent(typeof(Collider))]
public class OverworldMonster : OverworldEntity
{
    [Header("AI Settings")]
    [SerializeField] private float roamRadius = 6f;
    [SerializeField] private float idleDuration = 2f;
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float encounterRange = 2f;

    private Vector3 spawnPosition;
    private StateMachine stateMachine;
    private bool battleTriggered;

    public Transform PlayerTransform { get; private set; }
    public float IdleDuration => idleDuration;
    public float DetectionRange => detectionRange;
    public float EncounterRange => encounterRange;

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
        if (!CanMove || battleTriggered) return;
        stateMachine.Update();
    }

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
        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        transform.position += direction * (moveSpeed * Time.deltaTime);
    }

    public override void OnInteract(GameObject interactor)
    {
        if (battleTriggered) return;
        if (interactor.GetComponent<OverworldPlayerController>() == null) return;

        battleTriggered = true;
        Debug.Log($"Starting battle with {EntityName}!");

        if (BattleTransitionManager.Instance != null)
        {
            BattleTransitionManager.Instance.StartBattle(this);
        }
    }
}