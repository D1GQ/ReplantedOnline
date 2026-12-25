using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;
using ReplantedOnline.Patches.Replanted.Gameplay.Versus.Plants;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.PlantComponents;

/// <inheritdoc/>
[RegisterNetworkComponent(SeedType.Magnetshroom)]
internal sealed class MagnetShroomNetworkComponent : PlantNetworkComponent
{
    public sealed override void OnUpdate(Plant plant)
    {
        if (!Net.AmOwner)
        {
            if (Net.Target != null)
            {
                plant.MagnetShroomAttactItemOriginal(Net.Target);
                Net.Target = null;
            }
        }
    }
}
