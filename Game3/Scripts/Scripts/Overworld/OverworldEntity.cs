using UnityEngine;

/// <summary>
/// Shared base class for the player and monsters in the overworld.
/// Holds the common settings (name, speeds), the "can move" freeze flag
/// and a reference to the model's Animator.
/// </summary>
public abstract class OverworldEntity : MonoBehaviour, IOverworldEntity
{
    [Header("Entity Info")]
    [SerializeField] protected string entityName = "Entity";
    [SerializeField] protected float moveSpeed = 5f;      // walking speed in units per second
    [SerializeField] protected float rotationSpeed = 10f; // how quickly the model turns to face its direction

    public string EntityName => entityName;
    public float MoveSpeed => moveSpeed;

    // Set to false by BattleTransitionManager to freeze everyone during a battle
    public bool CanMove { get; set; } = true;

    // The Animator on the model (found automatically on a child object)
    public Animator Anim { get; protected set; }

    protected virtual void Awake()
    {
        // Models usually keep the Animator on a child object, so search children too
        Anim = GetComponentInChildren<Animator>();
    }

    // Each subclass implements its own movement (CharacterController for the player, transform for monsters)
    public abstract void Move(Vector3 direction);

    // Default interaction just logs; OverworldMonster overrides this to start a battle
    public virtual void OnInteract(GameObject interactor)
    {
        Debug.Log($"{interactor.name} interacted with {entityName}.");
    }
}
