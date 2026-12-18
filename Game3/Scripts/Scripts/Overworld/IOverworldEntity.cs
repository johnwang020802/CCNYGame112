using UnityEngine;

/// <summary>
/// Contract for anything that lives and moves in the overworld (the player and the monsters).
/// Other systems (like BattleTransitionManager or the player's trigger check) talk to
/// entities through this interface, so they don't need to know the exact class.
/// </summary>
public interface IOverworldEntity
{
    // Display name used in logs and battle messages
    string EntityName { get; }

    // When false the entity is frozen (e.g. while a battle is running)
    bool CanMove { get; set; }

    // Move in a world-space direction (each entity decides how fast / how it turns)
    void Move(Vector3 direction);

    // Called when another object (usually the player) touches or reaches this entity
    void OnInteract(GameObject interactor);
}
