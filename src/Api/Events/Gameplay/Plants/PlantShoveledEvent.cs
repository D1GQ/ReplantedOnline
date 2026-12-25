using ReplantedOnline.Network.Replanted.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Plants;

/// <inheritdoc/>
public sealed class PlantShoveledEvent : ROEvent<PlantShoveledEvent.Args>
{
    /// <summary>
    /// Arguments passed to <see cref="PlantShoveledEvent"/> handlers when a plant is shoveled.
    /// </summary>
    /// <param name="PlantNetworked">The networked plant that was shoveled.</param>
    public record Args(PlantNetworked PlantNetworked) : EventArgs
    {
        /// <summary>
        /// Gets or sets whether the shovel event should be cancelled.
        /// </summary>
        public bool Cancel { get; set; }
    }
}