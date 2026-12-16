using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;

namespace ReplantedOnline.Api.Events;

public sealed class PlantSpawningCmdEvent : ROEvent<PlantSpawningCmdEvent.Args>
{
    public record Args(SeedType SeedType, SpawnType SpawnType) : EventArgs
    {
        public bool Cancel { get; set; }
    }
}