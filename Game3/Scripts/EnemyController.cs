using UnityEngine;

public class EnemyController : MonoBehaviour
{
    public EnemyState currentState;
    public Transform player;

    [Header("Health & Knockback")]
    public int maxHealth = 3;
    public int currentHealth;
    public float knockbackForce = 15f;
    public float knockbackDuration = 0.2f;

    [Header("Movement")]
    public float moveSpeed = 3f;
    public float chaseDistance = 10f;
    public float attackDistance = 2f;

    private Animator animator;
    private float knockbackTimer;
    private Vector3 knockbackDirection;

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        currentState = EnemyState.Patrol;
        currentHealth = maxHealth;
        Debug.Log("Enemy Started");
    }

    private void Update()
    {
        switch (currentState)
        {
            case EnemyState.Idle: UpdateIdle(); break;
            case EnemyState.Patrol: UpdatePatrol(); break;
            case EnemyState.Chase: UpdateChase(); break;
            case EnemyState.Attack: UpdateAttack(); break;
            case EnemyState.Death: UpdateDeath(); break;
            case EnemyState.Knockback: UpdateKnockback(); break;
        }
    }

    private void UpdateIdle() { animator.Play("Idle"); }

    private void UpdatePatrol()
    {
        animator.Play("Walk");
        if (player == null) return;
        
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance < chaseDistance) currentState = EnemyState.Chase;
    }

    private void UpdateChase()
    {
        animator.Play("Walk");
        if (player == null) return;

        Vector3 targetPosition = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.LookAt(targetPosition);
        
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime);

        float distance = Vector3.Distance(transform.position, player.position);
        if (distance <= attackDistance) currentState = EnemyState.Attack;
        if (distance > chaseDistance) currentState = EnemyState.Patrol;
    }

    private void UpdateAttack()
    {
        animator.Play("Attack");
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > attackDistance) currentState = EnemyState.Chase;
    }

    private void UpdateKnockback()
    {
        // Don't play walk or attack animations while staggering
        animator.Play("Idle"); 

        knockbackTimer -= Time.deltaTime;
        
        // Push the enemy backward smoothly
        transform.position += knockbackDirection * knockbackForce * Time.deltaTime;

        if (knockbackTimer <= 0)
        {
            currentState = EnemyState.Chase;
        }
    }

    public void TakeDamage(int damageAmount, Vector3 damageSourcePosition)
    {
        if (currentState == EnemyState.Death) return;

        currentHealth -= damageAmount;
        Debug.Log("Enemy took damage! Current HP: " + currentHealth);

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            currentState = EnemyState.Death;

            // 1. Play the death animation once
            animator.Play("Death");
            
            // 2. Tell Unity to destroy this enemy after 2 seconds 
            Destroy(gameObject, 2f); 
        }
        else
        {
            knockbackDirection = (transform.position - damageSourcePosition).normalized;
            knockbackDirection.y = 0f;
            
            knockbackTimer = knockbackDuration;
            currentState = EnemyState.Knockback;
        }
    }

    private void UpdateDeath()
    {
        // The enemy is kinematic and locked to the terrain, so it just waits here until the 2-second Destroy timer finishes
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController playerScript = other.GetComponent<PlayerController>();
            if (playerScript != null)
            {
                // Check if the player is dashing
                if (playerScript.currentState == PlayerState.Dash)
                {
                    // Player is dashing: Only the enemy takes damage
                    this.TakeDamage(1, other.transform.position);
                    Debug.Log("Player dashed into enemy! Player takes no damage.");
                }
                else
                {
                    // Player is not dashing: Both take damage and knockback
                    playerScript.TakeDamage(1, transform.position);
                    this.TakeDamage(1, other.transform.position);
                }
            }
        }
    }
}