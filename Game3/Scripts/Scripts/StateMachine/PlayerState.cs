using UnityEngine;

/// <summary>
/// Base class for the player's movement states (Idle / Move / Air).
/// The states read input from OverworldPlayerController and tell the Animator what to show
/// (IsMoving, IsSprinting, IsGrounded, Jump). SafeSet... only sets parameters that exist.
/// </summary>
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

/// <summary>
/// IDLE: standing still. Goes to Move when WASD is pressed, or Air when jumping.
/// </summary>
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
            player.Anim.SafeResetTrigger("Jump"); // clear any leftover jump so it doesn't fire later
        }
    }

    public override void Update()
    {
        // Space while on the ground -> jump
        if (player.JumpPressed && player.IsGrounded)
        {
            stateMachine.ChangeState(player.AirState);
            return;
        }

        // Any movement input -> start walking
        if (player.MoveInput.sqrMagnitude > 0.01f)
        {
            stateMachine.ChangeState(player.MoveState);
        }
    }
}

/// <summary>
/// MOVE: walking or sprinting (hold Shift) in the direction the camera is facing.
/// Goes back to Idle when keys are released, or Air when jumping.
/// </summary>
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

        // Move relative to the camera, faster while sprinting
        float speed = player.IsSprinting ? player.SprintSpeed : player.MoveSpeed;
        Vector3 worldDir = player.GetCameraRelativeDirection(player.MoveInput);
        player.MoveAlongWorldDirection(worldDir, speed);

        // Keep the walk / sprint animation in sync with what the player is doing
        if (player.Anim != null)
        {
            player.Anim.SafeSetFloat("Speed", player.IsSprinting ? 2f : 1f);
            player.Anim.SafeSetBool("IsMoving", true);
            player.Anim.SafeSetBool("IsSprinting", player.IsSprinting);
        }
    }
}

/// <summary>
/// AIR: jumping or falling. The player can still steer in the air.
/// Lands back into Move or Idle depending on whether keys are held.
/// </summary>
public class PlayerAirState : PlayerState
{
    public PlayerAirState(OverworldPlayerController player, StateMachine stateMachine)
        : base(player, stateMachine) { }

    public override void Enter()
    {
        // Only push upwards if this is a real jump (not walking off a ledge)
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

        // Landed: keep moving if keys are held, otherwise stand still
        if (player.IsGrounded)
        {
            stateMachine.ChangeState(player.MoveInput.sqrMagnitude > 0.01f ? player.MoveState : player.IdleState);
        }
    }
}
