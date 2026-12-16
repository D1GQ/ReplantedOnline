using ReplantedOnline.Network.Reloaded.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Plants;

public sealed class PlantSpawnedEvent : ROEvent<PlantSpawnedEvent.Args>
{
    public record Args(PlantNetworked PlantNetworked) : EventArgs;
}