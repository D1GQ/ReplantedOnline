using ReplantedOnline.Network.Replanted.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Plants;

/// <inheritdoc/>
public sealed class PlantDieEvent : ROEvent<PlantDieEvent.Args>
{
    /// <summary>
    /// Arguments passed to <see cref="PlantDieEvent"/> handlers when a plant dies.
    /// </summary>
    /// <param name="PlantNetworked">The networked plant that died.</param>
    public record Args(PlantNetworked PlantNetworked) : EventArgs
    {
        /// <summary>
        /// Gets or sets whether the death event should be cancelled.
        /// </summary>
        public bool Cancel { get; set; }
    }
}