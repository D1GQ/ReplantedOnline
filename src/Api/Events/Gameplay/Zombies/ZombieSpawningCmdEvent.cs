using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;

namespace ReplantedOnline.Api.Events.Gameplay.Zombies;

public sealed class ZombieSpawningCmdEvent : ROEvent<ZombieSpawningCmdEvent.Args>
{
    public record Args(ZombieType ZombieType, SpawnType SpawnType) : EventArgs
    {
        public bool Cancel { get; set; }
    }
}