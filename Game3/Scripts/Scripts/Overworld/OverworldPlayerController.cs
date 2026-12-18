using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controls the player in the overworld: WASD to move (relative to the camera),
/// Left Shift to sprint, Space to jump. Movement decisions are made by a state machine
/// (Idle / Move / Air, see PlayerState.cs); this class reads input, applies gravity
/// and starts interactions when the player touches something.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class OverworldPlayerController : OverworldEntity
{
    [Header("Movement & Physics")]
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private Transform cameraTransform; // movement is relative to where this camera faces

    private CharacterController controller;
    private StateMachine stateMachine;
    private Vector3 velocity; // only the vertical part is used (gravity / jumping)

    public float SprintSpeed => sprintSpeed;
    public bool IsGrounded => controller != null && controller.isGrounded;

    // Input for this frame, read once in ReadInput() and used by the states
    public Vector2 MoveInput { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool JumpPressed { get; private set; }

    public PlayerIdleState IdleState { get; private set; }
    public PlayerMoveState MoveState { get; private set; }
    public PlayerAirState AirState { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        controller = GetComponent<CharacterController>();

        // Fall back to the main camera if none was assigned in the Inspector
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        stateMachine = new StateMachine();
        IdleState = new PlayerIdleState(this, stateMachine);
        MoveState = new PlayerMoveState(this, stateMachine);
        AirState = new PlayerAirState(this, stateMachine);
    }

    void Start()
    {
        stateMachine.Initialize(IdleState);
    }

    void Update()
    {
        // While frozen (e.g. during a battle) clear input so nothing carries over afterwards
        if (!CanMove)
        {
            MoveInput = Vector2.zero;
            IsSprinting = false;
            JumpPressed = false;
            return;
        }

        ReadInput();
        stateMachine.Update();
        ApplyGravity();
    }

    // Read WASD / Shift / Space using the new Input System
    private void ReadInput()
    {
        Vector2 input = Vector2.zero;
        IsSprinting = false;
        JumpPressed = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed) input.y -= 1f;
            if (Keyboard.current.dKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed) input.x -= 1f;

            IsSprinting = Keyboard.current.leftShiftKey.isPressed;
            JumpPressed = Keyboard.current.spaceKey.wasPressedThisFrame;
        }

        // Normalise so moving diagonally isn't faster than moving straight
        MoveInput = input.normalized;
    }

    // Turn 2D input into a world direction based on where the camera is looking
    public Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.01f) return Vector3.zero;

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;

        // Flatten so looking up/down doesn't make the player walk into the sky or ground
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        return (forward * input.y + right * input.x).normalized;
    }

    public void ApplyJump()
    {
        velocity.y = jumpForce;
    }

    public void MoveAlongWorldDirection(Vector3 direction, float speed)
    {
        // Smoothly turn to face where we're going
        if (direction.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        controller.Move(direction * (speed * Time.deltaTime));
    }

    public override void Move(Vector3 direction)
    {
        MoveAlongWorldDirection(direction, IsSprinting ? sprintSpeed : moveSpeed);
    }

    private void ApplyGravity()
    {
        // Small downward push while grounded keeps the controller snapped to slopes
        if (controller.isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(new Vector3(0f, velocity.y, 0f) * Time.deltaTime);
    }

    // Touching a monster (or anything else that implements IOverworldEntity) interacts with it
    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<IOverworldEntity>(out var entity))
        {
            entity.OnInteract(gameObject);
        }
    }
}
