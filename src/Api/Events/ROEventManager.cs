using ReplantedOnline.Api.Events.Gameplay.Plants;
using ReplantedOnline.Api.Events.Gameplay.Zombies;

namespace ReplantedOnline.Api.Events;

public sealed class ROEventManager
{
    public readonly PlantSpawningCmdEvent PlantSpawningCmdEvent = new();
    public readonly PlantSpawnedEvent PlantSpawnedEvent = new();
    public readonly PlantDieEvent PlantDieEvent = new();
    public readonly PlantDieEvent PlantShoveledEvent = new();

    public readonly ZombieSpawningCmdEvent ZombieSpawningCmdEvent = new();
    public readonly ZombieSpawnedEvent ZombieSpawnedEvent = new();
    public readonly ZombieDieEvent ZombieDieEvent = new();
}