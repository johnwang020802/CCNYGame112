using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    [Header("UI")]
    public TMPro.TextMeshProUGUI healthText; 
    public Image staminaBar; 

    [Header("Health & Knockback")]
    public int maxHealth = 3;
    public int currentHealth;
    public float knockbackForce = 15f;
    public float knockbackDuration = 0.2f;

    [Header("Stamina System")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float sprintStaminaCost = 25f; 
    public float dashStaminaCost = 30f;   
    public float staminaRegenRate = 15f;  
    public float exhaustionDuration = 3f; 
    public float exhaustedSpeed = 2.5f;   

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float runSpeed = 10f; 
    public float jumpForce = 8f;
    public float gravity = -20f;
    public float dashSpeed = 15f;
    public float dashDuration = 0.3f;

    public PlayerState currentState;

    private CharacterController controller;
    private Animator animator;

    private Vector3 velocity;
    private float dashTimer;
    private float knockbackTimer;
    private Vector3 knockbackDirection;

    private bool isExhausted;
    private float exhaustionTimer;

    public bool IsGrounded => controller.isGrounded;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>(); 

        currentState = PlayerState.Idle;
        
        currentHealth = maxHealth;
        currentStamina = maxStamina;
        isExhausted = false;
        
        UpdateHealthUI();
        UpdateStaminaUI();
    }

    private void Update()
    {
        if (isExhausted)
        {
            exhaustionTimer -= Time.deltaTime;
            if (exhaustionTimer <= 0)
            {
                isExhausted = false; 
            }
        }

        if (currentState != PlayerState.Run && currentState != PlayerState.Dash)
        {
            if (currentStamina < maxStamina)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                if (currentStamina > maxStamina) currentStamina = maxStamina;
                UpdateStaminaUI();
            }
        }

        switch (currentState)
        {
            case PlayerState.Idle: UpdateIdle(); break;
            case PlayerState.Walk: UpdateWalk(); break;
            case PlayerState.Run: UpdateRun(); break;
            case PlayerState.Jump: UpdateJump(); break;
            case PlayerState.Dash: UpdateDash(); break;
            case PlayerState.Death: UpdateDeath(); break;
            case PlayerState.Knockback: UpdateKnockback(); break;
        }

        // Suspend gravity during Knockback and Dash so you shoot straight horizontally
        if (currentState != PlayerState.Knockback && currentState != PlayerState.Dash)
        {
            if (controller.isGrounded && velocity.y < 0)
                velocity.y = -2f;

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
        }
    }

    private void UpdateIdle()
    {
        if (animator != null) animator.Play("Idle");

        if (Keyboard.current.wKey.isPressed || Keyboard.current.aKey.isPressed ||
            Keyboard.current.sKey.isPressed || Keyboard.current.dKey.isPressed)
        {
            if (Keyboard.current.leftShiftKey.isPressed && currentStamina > 0 && !isExhausted)
                currentState = PlayerState.Run;
            else
                currentState = PlayerState.Walk;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            velocity.y = jumpForce;
            currentState = PlayerState.Jump;
        }

        if (Keyboard.current.eKey.wasPressedThisFrame && currentStamina >= dashStaminaCost && !isExhausted)
        {
            ConsumeDashStamina();
        }
    }

    private void UpdateWalk()
    {
        if (animator != null) animator.Play("Walk");

        float currentSpeed = isExhausted ? exhaustedSpeed : moveSpeed;
        MoveCharacter(currentSpeed);

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            velocity.y = jumpForce;
            currentState = PlayerState.Jump;
        }

        if (Keyboard.current.leftShiftKey.isPressed && currentStamina > 0 && !isExhausted)
        {
            currentState = PlayerState.Run;
        }

        if (Keyboard.current.eKey.wasPressedThisFrame && currentStamina >= dashStaminaCost && !isExhausted)
        {
            ConsumeDashStamina();
        }
    }

    private void UpdateRun()
    {
        if (animator != null) animator.Play("Run");

        MoveCharacter(runSpeed);

        currentStamina -= sprintStaminaCost * Time.deltaTime;
        UpdateStaminaUI();

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            velocity.y = jumpForce;
            currentState = PlayerState.Jump;
        }

        if (Keyboard.current.eKey.wasPressedThisFrame && currentStamina >= dashStaminaCost)
        {
            ConsumeDashStamina();
        }
        else if (currentStamina <= 0)
        {
            currentStamina = 0;
            isExhausted = true;
            exhaustionTimer = exhaustionDuration;
            currentState = PlayerState.Walk;
        }
        else if (!Keyboard.current.leftShiftKey.isPressed)
        {
            currentState = PlayerState.Walk;
        }
    }

    private void UpdateJump()
    {
        if (animator != null) animator.Play("Jump");

        float currentSpeed = moveSpeed;
        
        if (Keyboard.current.leftShiftKey.isPressed && currentStamina > 0 && !isExhausted)
            currentSpeed = runSpeed;
        else if (isExhausted)
            currentSpeed = exhaustedSpeed;

        MoveCharacter(currentSpeed, false); 

        if (controller.isGrounded && velocity.y <= 0)
        {
            currentState = PlayerState.Idle;
        }

        // Check for dash input while in the air
        if (Keyboard.current.eKey.wasPressedThisFrame && currentStamina >= dashStaminaCost && !isExhausted)
        {
            ConsumeDashStamina();
        }
    }

    private void UpdateDash()
    {
        if (animator != null) animator.Play("Dash");

        dashTimer -= Time.deltaTime;
        controller.Move(transform.forward * dashSpeed * Time.deltaTime);
        
        if (dashTimer <= 0) 
        {
            // When the dash finishes, check if we are in the air or on the ground
            if (controller.isGrounded)
                currentState = PlayerState.Idle;
            else
                currentState = PlayerState.Jump;
        }
    }

    private void UpdateKnockback()
    {
        if (animator != null) animator.Play("Idle");

        knockbackTimer -= Time.deltaTime;

        if (controller.isGrounded && velocity.y < 0) velocity.y = -2f;
        velocity.y += gravity * Time.deltaTime;

        Vector3 move = (knockbackDirection * knockbackForce) + (Vector3.up * velocity.y);
        controller.Move(move * Time.deltaTime);

        if (knockbackTimer <= 0) currentState = PlayerState.Idle;
    }

    private void MoveCharacter(float speed, bool canTransitionToIdle = true)
    {
        float inputX = 0f, inputZ = 0f;
        if (Keyboard.current.aKey.isPressed) inputX = -1f;
        if (Keyboard.current.dKey.isPressed) inputX = 1f;
        if (Keyboard.current.wKey.isPressed) inputZ = 1f;
        if (Keyboard.current.sKey.isPressed) inputZ = -1f;

        Vector3 cameraForward = Camera.main.transform.forward;
        cameraForward.y = 0f; cameraForward.Normalize();

        Vector3 cameraRight = Camera.main.transform.right;
        cameraRight.y = 0f; cameraRight.Normalize();

        Vector3 move = (cameraForward * inputZ) + (cameraRight * inputX);
        controller.Move(move.normalized * speed * Time.deltaTime);

        if (move != Vector3.zero) transform.forward = move;

        if (canTransitionToIdle && move == Vector3.zero)
            currentState = PlayerState.Idle;
    }

    private void ConsumeDashStamina()
    {
        currentStamina -= dashStaminaCost;
        UpdateStaminaUI();
        dashTimer = dashDuration;
        
        // Reset falling velocity to 0 so the air dash goes straight forward
        velocity.y = 0f; 
        
        currentState = PlayerState.Dash;
    }

    public void TakeDamage(int damageAmount, Vector3 damageSourcePosition)
    {
        if (currentState == PlayerState.Death) return;

        currentHealth -= damageAmount;
        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            currentState = PlayerState.Death;

            // 1. Play the death animation once
            if (animator != null) animator.Play("Death");
            
            // 2. Tell Unity to destroy this object after 2 seconds (adjust this number to match your animation length)
            Destroy(gameObject, 2f); 
        }
        else
        {
            knockbackDirection = (transform.position - damageSourcePosition).normalized;
            knockbackDirection.y = 0f; 
            knockbackTimer = knockbackDuration;
            currentState = PlayerState.Knockback;
        }
    }

    private void UpdateDeath()
    {
        // Keep applying gravity while dead so the player doesn't float if killed in mid-air
        if (controller.isGrounded && velocity.y < 0) velocity.y = -2f;
        velocity.y += gravity * Time.deltaTime;
        controller.Move(Vector3.up * velocity.y * Time.deltaTime);
    }

    private void UpdateHealthUI()
    {
        if (healthText != null) healthText.text = "HP: " + currentHealth;
    }

    private void UpdateStaminaUI()
    {
        if (staminaBar != null) 
        {
            staminaBar.fillAmount = currentStamina / maxStamina;
        }
    }
}