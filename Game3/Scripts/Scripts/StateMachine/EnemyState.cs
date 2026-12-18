using UnityEngine;

/// <summary>
/// Base class for the overworld monster AI states. Each state gets the monster it
/// controls and the state machine, so it can tell the monster what to do and switch states.
/// </summary>
public abstract class EnemyState : IState
{
    protected OverworldMonster monster;
    protected StateMachine stateMachine;

    protected EnemyState(OverworldMonster monster, StateMachine stateMachine)
    {
        this.monster = monster;
        this.stateMachine = stateMachine;
    }

    public virtual void Enter() { }
    public virtual void Update() { }
    public virtual void Exit() { }
}

/// <summary>
/// IDLE: stand still for a short time, then go for a walk.
/// Switches to Chase immediately if the player comes close.
/// </summary>
public class EnemyIdleState : EnemyState
{
    private float timer;

    public EnemyIdleState(OverworldMonster monster, StateMachine stateMachine)
        : base(monster, stateMachine) { }

    public override void Enter()
    {
        timer = monster.IdleDuration; // how long to wait before patrolling
        if (monster.Anim != null)
        {
            monster.Anim.SafeSetFloat("Speed", 0f); // standing animation
        }
    }

    public override void Update()
    {
        if (monster.IsPlayerInRange(monster.DetectionRange))
        {
            stateMachine.ChangeState(monster.ChaseState);
            return;
        }

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            stateMachine.ChangeState(monster.PatrolState);
        }
    }
}

/// <summary>
/// PATROL: walk to a random point near the spawn area, then go back to Idle.
/// Switches to Chase if the player comes close.
/// </summary>
public class EnemyPatrolState : EnemyState
{
    private Vector3 targetPoint;

    public EnemyPatrolState(OverworldMonster monster, StateMachine stateMachine)
        : base(monster, stateMachine) { }

    public override void Enter()
    {
        targetPoint = monster.GetRandomPatrolPoint();
        if (monster.Anim != null)
        {
            monster.Anim.SafeSetFloat("Speed", 1f); // walking animation
        }
    }

    public override void Update()
    {
        if (monster.IsPlayerInRange(monster.DetectionRange))
        {
            stateMachine.ChangeState(monster.ChaseState);
            return;
        }

        Vector3 toTarget = targetPoint - monster.transform.position;
        toTarget.y = 0f; // ignore height so slopes don't matter

        // Close enough to the patrol point: rest for a bit
        if (toTarget.magnitude < 0.5f)
        {
            stateMachine.ChangeState(monster.IdleState);
            return;
        }

        monster.Move(toTarget.normalized);
    }
}

/// <summary>
/// CHASE: run straight at the player. Starts a battle when close enough, and gives up
/// (back to Idle) if the player gets away (a little beyond detection range).
/// </summary>
public class EnemyChaseState : EnemyState
{
    public EnemyChaseState(OverworldMonster monster, StateMachine stateMachine)
        : base(monster, stateMachine) { }

    public override void Enter()
    {
        if (monster.Anim != null)
        {
            monster.Anim.SafeSetFloat("Speed", 2f); // running animation
        }
    }

    public override void Update()
    {
        // Caught the player: start the battle
        if (monster.IsPlayerInRange(monster.EncounterRange))
        {
            monster.OnInteract(monster.PlayerTransform.gameObject);
            return;
        }

        // Player escaped (25% extra range so it doesn't flicker between states at the edge)
        if (!monster.IsPlayerInRange(monster.DetectionRange * 1.25f))
        {
            stateMachine.ChangeState(monster.IdleState);
            return;
        }

        if (monster.PlayerTransform != null)
        {
            Vector3 toPlayer = monster.PlayerTransform.position - monster.transform.position;
            toPlayer.y = 0f;
            monster.Move(toPlayer.normalized);
        }
    }
}
