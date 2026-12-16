using ReplantedOnline.Network.Reloaded.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Zombies;

public sealed class ZombieSpawnedEvent : ROEvent<ZombieSpawnedEvent.Args>
{
    public record Args(ZombieNetworked ZombieNetworked) : EventArgs;
}