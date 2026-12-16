using ReplantedOnline.Network.Reloaded.Client.Object.Gameplay;

namespace ReplantedOnline.Api.Events.Gameplay.Zombies;

public sealed class ZombieDieEvent : ROEvent<ZombieDieEvent.Args>
{
    public record Args(ZombieNetworked ZombieNetworked, bool IsDeathAnimation) : EventArgs
    {
        public bool Cancel { get; set; }
    }
}