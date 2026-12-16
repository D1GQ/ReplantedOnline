using ReplantedOnline.Network.Reloaded.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Plants;

public sealed class PlantDieEvent : ROEvent<PlantDieEvent.Args>
{
    public record Args(PlantNetworked PlantNetworked) : EventArgs
    {
        public bool Cancel { get; set; }
    }
}
