using ReplantedOnline.Network.Replanted.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Plants;

/// <inheritdoc/>
public sealed class PlantSpawnedEvent : ROEvent<PlantSpawnedEvent.Args>
{
    /// <summary>
    /// Arguments passed to <see cref="PlantSpawnedEvent"/> handlers when a plant spawns.
    /// </summary>
    /// <param name="PlantNetworked">The networked plant that was spawned.</param>
    public record Args(PlantNetworked PlantNetworked) : EventArgs;
}