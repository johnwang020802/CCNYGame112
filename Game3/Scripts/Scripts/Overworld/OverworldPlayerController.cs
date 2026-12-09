using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class OverworldPlayerController : OverworldEntity
{
    [Header("Movement & Physics")]
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private Transform cameraTransform;

    private CharacterController controller;
    private StateMachine stateMachine;
    private Vector3 velocity;

    public float SprintSpeed => sprintSpeed;
    public bool IsGrounded => controller != null && controller.isGrounded;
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

        MoveInput = input.normalized;
    }

    public Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.01f) return Vector3.zero;

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;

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
        if (controller.isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(new Vector3(0f, velocity.y, 0f) * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<IOverworldEntity>(out var entity))
        {
            entity.OnInteract(gameObject);
        }
    }
}