using UnityEngine;

public interface IOverworldEntity
{
    string EntityName { get; }
    bool CanMove { get; set; }
    void Move(Vector3 direction);
    void OnInteract(GameObject interactor);
}