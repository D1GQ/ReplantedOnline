using ReplantedOnline.Api.Events.Gameplay.Plants;
using ReplantedOnline.Api.Events.Gameplay.Zombies;

namespace ReplantedOnline.Api.Events;

/// <summary>
/// Central manager for all gameplay events in Replanted Online.
/// </summary>
public sealed class ROEventManager
{
    /// <summary>
    /// Event that fires when a plant spawn network command is issued.
    /// </summary>
    public readonly PlantSpawningCmdEvent PlantSpawningCmdEvent = new();

    /// <summary>
    /// Event that fires after a plant has been spawned.
    /// </summary>
    public readonly PlantSpawnedEvent PlantSpawnedEvent = new();

    /// <summary>
    /// Event that fires when a plant dies.
    /// </summary>
    public readonly PlantDieEvent PlantDieEvent = new();

    /// <summary>
    /// Event that fires when a plant is shoveled.
    /// </summary>
    public readonly PlantDieEvent PlantShoveledEvent = new();

    /// <summary>
    /// Event that fires when a zombie spawn command is issued.
    /// </summary>
    public readonly ZombieSpawningCmdEvent ZombieSpawningCmdEvent = new();

    /// <summary>
    /// Event that fires after a zombie has been spawned.
    /// </summary>
    public readonly ZombieSpawnedEvent ZombieSpawnedEvent = new();

    /// <summary>
    /// Event that fires when a zombie dies.
    /// </summary>
    public readonly ZombieDieEvent ZombieDieEvent = new();
}