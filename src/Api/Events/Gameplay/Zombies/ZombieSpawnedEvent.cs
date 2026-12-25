using ReplantedOnline.Network.Replanted.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Zombies;

/// <inheritdoc/>
public sealed class ZombieSpawnedEvent : ROEvent<ZombieSpawnedEvent.Args>
{
    /// <summary>
    /// Arguments passed to <see cref="ZombieSpawnedEvent"/> handlers when a zombie spawns.
    /// </summary>
    /// <param name="ZombieNetworked">The networked zombie that was spawned.</param>
    public record Args(ZombieNetworked ZombieNetworked) : EventArgs;
}