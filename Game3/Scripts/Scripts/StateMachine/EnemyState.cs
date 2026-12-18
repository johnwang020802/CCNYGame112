using UnityEngine;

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

public class EnemyIdleState : EnemyState
{
    private float timer;

    public EnemyIdleState(OverworldMonster monster, StateMachine stateMachine)
        : base(monster, stateMachine) { }

    public override void Enter()
    {
        timer = monster.IdleDuration;
        if (monster.Anim != null)
        {
            monster.Anim.SafeSetFloat("Speed", 0f);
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
            monster.Anim.SafeSetFloat("Speed", 1f);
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
        toTarget.y = 0f;

        if (toTarget.magnitude < 0.5f)
        {
            stateMachine.ChangeState(monster.IdleState);
            return;
        }

        monster.Move(toTarget.normalized);
    }
}

public class EnemyChaseState : EnemyState
{
    public EnemyChaseState(OverworldMonster monster, StateMachine stateMachine)
        : base(monster, stateMachine) { }

    public override void Enter()
    {
        if (monster.Anim != null)
        {
            monster.Anim.SafeSetFloat("Speed", 2f);
        }
    }

    public override void Update()
    {
        if (monster.IsPlayerInRange(monster.EncounterRange))
        {
            monster.OnInteract(monster.PlayerTransform.gameObject);
            return;
        }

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
