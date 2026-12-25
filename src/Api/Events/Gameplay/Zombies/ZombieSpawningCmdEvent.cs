using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;

namespace ReplantedOnline.Api.Events.Gameplay.Zombies;

/// <inheritdoc/>
public sealed class ZombieSpawningCmdEvent : ROEvent<ZombieSpawningCmdEvent.Args>
{
    /// <summary>
    /// Arguments passed to <see cref="ZombieSpawningCmdEvent"/> handlers when a zombie spawn command is issued.
    /// </summary>
    /// <param name="ZombieType">The type of zombie being spawned.</param>
    /// <param name="SpawnType">How the zombie is being spawned (e.g. wave, versus, etc.).</param>
    public record Args(ZombieType ZombieType, SpawnType SpawnType) : EventArgs
    {
        /// <summary>
        /// Gets or sets whether the spawn command should be cancelled.
        /// </summary>
        public bool Cancel { get; set; }
    }
}