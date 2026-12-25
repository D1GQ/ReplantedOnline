using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Network;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;
using ReplantedOnline.Patches.Replanted.Gameplay.Versus.Plants;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.PlantComponents;

/// <inheritdoc/>
[RegisterNetworkComponent(SeedType.Umbrella)]
internal sealed class UmbrellaNetworkComponent : PlantNetworkComponent
{
    [MethodRpc(LocalExecution.None)]
    internal void RpcHitAndDoSpecial()
    {
        Net.Plant?.DoSpecialOriginal();
    }
}
