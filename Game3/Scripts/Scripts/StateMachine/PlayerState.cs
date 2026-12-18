using UnityEngine;

public abstract class PlayerState : IState
{
    protected OverworldPlayerController player;
    protected StateMachine stateMachine;

    protected PlayerState(OverworldPlayerController player, StateMachine stateMachine)
    {
        this.player = player;
        this.stateMachine = stateMachine;
    }

    public virtual void Enter() { }
    public virtual void Update() { }
    public virtual void Exit() { }
}

public class PlayerIdleState : PlayerState
{
    public PlayerIdleState(OverworldPlayerController player, StateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        if (player.Anim != null)
        {
            player.Anim.SafeSetFloat("Speed", 0f);
            player.Anim.SafeSetBool("IsMoving", false);
            player.Anim.SafeSetBool("IsSprinting", false);
            player.Anim.SafeSetBool("IsGrounded", true);
            player.Anim.SafeResetTrigger("Jump");
        }
    }

    public override void Update()
    {
        if (player.JumpPressed && player.IsGrounded)
        {
            stateMachine.ChangeState(player.AirState);
            return;
        }

        if (player.MoveInput.sqrMagnitude > 0.01f)
        {
            stateMachine.ChangeState(player.MoveState);
        }
    }
}

public class PlayerMoveState : PlayerState
{
    public PlayerMoveState(OverworldPlayerController player, StateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        if (player.Anim != null)
        {
            player.Anim.SafeSetBool("IsGrounded", true);
            player.Anim.SafeSetBool("IsMoving", true);
            player.Anim.SafeResetTrigger("Jump");
        }
    }

    public override void Update()
    {
        if (player.JumpPressed && player.IsGrounded)
        {
            stateMachine.ChangeState(player.AirState);
            return;
        }

        if (player.MoveInput.sqrMagnitude <= 0.01f)
        {
            stateMachine.ChangeState(player.IdleState);
            return;
        }

        float speed = player.IsSprinting ? player.SprintSpeed : player.MoveSpeed;
        Vector3 worldDir = player.GetCameraRelativeDirection(player.MoveInput);
        player.MoveAlongWorldDirection(worldDir, speed);

        if (player.Anim != null)
        {
            player.Anim.SafeSetFloat("Speed", player.IsSprinting ? 2f : 1f);
            player.Anim.SafeSetBool("IsMoving", true);
            player.Anim.SafeSetBool("IsSprinting", player.IsSprinting);
        }
    }
}

public class PlayerAirState : PlayerState
{
    public PlayerAirState(OverworldPlayerController player, StateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        if (player.IsGrounded)
        {
            player.ApplyJump();
        }

        if (player.Anim != null)
        {
            player.Anim.SafeSetBool("IsGrounded", false);
            player.Anim.SafeSetTrigger("Jump");
        }
    }

    public override void Update()
    {
        if (player.MoveInput.sqrMagnitude > 0.01f)
        {
            float speed = player.IsSprinting ? player.SprintSpeed : player.MoveSpeed;
            Vector3 worldDir = player.GetCameraRelativeDirection(player.MoveInput);
            player.MoveAlongWorldDirection(worldDir, speed);
        }

        if (player.IsGrounded)
        {
            stateMachine.ChangeState(player.MoveInput.sqrMagnitude > 0.01f ? player.MoveState : player.IdleState);
        }
    }
}
