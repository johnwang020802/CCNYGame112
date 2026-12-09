using UnityEngine;

public abstract class OverworldEntity : MonoBehaviour, IOverworldEntity
{
    [Header("Entity Info")]
    [SerializeField] protected string entityName = "Entity";
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float rotationSpeed = 10f;

    public string EntityName => entityName;
    public float MoveSpeed => moveSpeed;
    public bool CanMove { get; set; } = true;
    public Animator Anim { get; protected set; }

    protected virtual void Awake()
    {
        Anim = GetComponentInChildren<Animator>();
    }

    public abstract void Move(Vector3 direction);

    public virtual void OnInteract(GameObject interactor)
    {
        Debug.Log($"{interactor.name} interacted with {entityName}.");
    }
}