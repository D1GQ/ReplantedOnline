using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Network.Reloaded.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events;

public sealed class ROEventManager
{
    public readonly ROEvent<PlantSpawningCmdEventArgs> PlantSpawningCmdEvent = new();
    public record PlantSpawningCmdEventArgs : ROEvent.EventArgs
    {
        public SeedType SeedType { get; internal set; }
        public SpawnType SpawnType { get; internal set; }
        public bool Cancel { get; set; }
    }

    public readonly ROEvent<PlantSpawnedEventArgs> PlantSpawnedEvent = new();
    public record PlantSpawnedEventArgs(PlantNetworked PlantNetworked) : ROEvent.EventArgs;

    public readonly ROEvent<PlantDieEventArgs> PlantDieEvent = new();
    public record PlantDieEventArgs(PlantNetworked PlantNetworked) : ROEvent.EventArgs
    {
        public bool Cancel { get; set; }
    }


    public readonly ROEvent<ZombieSpawningCmdEventArgs> ZombieSpawningCmdEvent = new();
    public record ZombieSpawningCmdEventArgs : ROEvent.EventArgs
    {
        public ZombieType ZombieType { get; internal set; }
        public SpawnType SpawnType { get; internal set; }
        public bool Cancel { get; set; }
    }

    public readonly ROEvent<ZombieSpawnedEventArgs> ZombieSpawnedEvent = new();
    public record ZombieSpawnedEventArgs(ZombieNetworked ZombieNetworked) : ROEvent.EventArgs;

    public readonly ROEvent<ZombieDieEventArgs> ZombieDieEvent = new();
    public record ZombieDieEventArgs(ZombieNetworked ZombieNetworked) : ROEvent.EventArgs
    {
        public bool IsDeathAnimation { get; internal set; }
        public bool Cancel { get; set; }
    }
}