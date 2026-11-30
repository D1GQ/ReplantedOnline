using ReplantedOnline.Network.Reloaded.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events;

public sealed class ROEventManager
{
    public readonly ROEvent<PlantDieEventArgs> PlantDieEvent = new();
    public record PlantDieEventArgs(PlantNetworked PlantNetworked) : ROEvent.EventArgs
    {
        public bool Cancel { get; set; }
    }
}