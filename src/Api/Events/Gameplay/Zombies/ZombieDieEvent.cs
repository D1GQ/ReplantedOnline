using ReplantedOnline.Network.Replanted.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Zombies;

/// <inheritdoc/>
public sealed class ZombieDieEvent : ROEvent<ZombieDieEvent.Args>
{
    /// <summary>
    /// Arguments passed to <see cref="ZombieDieEvent"/> handlers when a zombie dies.
    /// </summary>
    /// <param name="ZombieNetworked">The networked zombie that died.</param>
    /// <param name="IsDeathAnimation">
    /// <see langword="true"/> if the death is being played as an animation only;
    /// otherwise <see langword="false"/>.
    /// </param>
    public record Args(ZombieNetworked ZombieNetworked, bool IsDeathAnimation) : EventArgs
    {
        /// <summary>
        /// Gets or sets whether the death event should be cancelled.
        /// </summary>
        public bool Cancel { get; set; }
    }
}