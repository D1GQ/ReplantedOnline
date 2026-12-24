using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;

namespace ReplantedOnline.Api.Events.Gameplay.Plants;

/// <inheritdoc/>
public sealed class PlantSpawningCmdEvent : ROEvent<PlantSpawningCmdEvent.Args>
{
    /// <summary>
    /// Arguments passed to <see cref="PlantSpawningCmdEvent"/> handlers when a plant spawn command is issued.
    /// </summary>
    /// <param name="SeedType">The type of plant (seed) being spawned.</param>
    /// <param name="SpawnType">How the plant is being spawned (e.g. planted, versus, etc.).</param>
    public record Args(SeedType SeedType, SpawnType SpawnType) : EventArgs
    {
        /// <summary>
        /// Gets or sets whether the spawn command should be cancelled.
        /// </summary>
        public bool Cancel { get; set; }
    }
}