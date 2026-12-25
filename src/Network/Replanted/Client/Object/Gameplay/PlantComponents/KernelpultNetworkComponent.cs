using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Modules.Replanted;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;
using ReplantedOnline.Patches.Replanted.Gameplay.Versus.Plants;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.PlantComponents;

/// <inheritdoc/>
[RegisterNetworkComponent(SeedType.Kernelpult)]
internal sealed class KernelpultNetworkComponent : PlantNetworkComponent
{
    private PlantWeapon _plantWeapon;
    internal void RandomizeWeapon()
    {
        var rand = Common.Rand(100);
        if (rand > 25)
        {
            _plantWeapon = PlantWeapon.Primary;
        }
        else
        {
            _plantWeapon = PlantWeapon.Secondary;
        }

        SetVisuals(_plantWeapon);
    }

    internal void SetVisuals(PlantWeapon plantWeapon)
    {
        if (Net.Plant == null)
            return;

        if (plantWeapon == PlantWeapon.Primary)
        {
            Net.Plant.mController.AssignRenderGroupToPrefixOriginal(Animations.KERNELPULT_KERNAL_OBJECT, 0);
            Net.Plant.mController.AssignRenderGroupToPrefixOriginal(Animations.KERNELPULT_BUTTER_OBJECT, -1);
        }
        else
        {
            Net.Plant.mController.AssignRenderGroupToPrefixOriginal(Animations.KERNELPULT_BUTTER_OBJECT, 0);
            Net.Plant.mController.AssignRenderGroupToPrefixOriginal(Animations.KERNELPULT_KERNAL_OBJECT, -1);
        }
    }

    internal PlantWeapon GetWeapon()
    {
        return _plantWeapon;
    }
}
