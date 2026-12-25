using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Network;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;

/// <inheritdoc/>
[RegisterNetworkComponent(SeedType.Cherrybomb)]
[RegisterNetworkComponent(SeedType.Jalapeno)]
[RegisterNetworkComponent(SeedType.Doomshroom)]
[RegisterNetworkComponent(SeedType.Iceshroom)]
[RegisterNetworkComponent(SeedType.InstantCoffee)]
public class PlantSpecialNetworkComponent : PlantNetworkComponent
{
    private bool _isDoingSpecial;

    /// <inheritdoc/>
    public override void OnUpdate(Plant plant)
    {
        if (Net.AmOwner)
        {
            if (!plant.mIsAsleep &&
                plant.mDoSpecialCountdown < 5)
            {
                if (!_isDoingSpecial)
                {
                    RpcDoSpecial();
                }
            }
        }
        else
        {
            plant.mDoSpecialCountdown = int.MaxValue;
        }
    }

    /// <summary>
    /// Executes the plant's special attack across the network.
    /// </summary>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [MethodRpc(LocalExecution.Before)]
    public void RpcDoSpecial(MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (_isDoingSpecial)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        _isDoingSpecial = true;

        if (rpcInfo.IsLocal)
        {
            Net.Dying = true;
            DoSpecial_PlantSide();
            Net.DespawnAndDestroyWhenDeadOrNull(true);
        }
        else
        {
            DoSpecial();
            Net.IsReadyToDespawn = true;
        }
    }

    /// <summary>
    /// Performs the special behavior on non owning clients.
    /// </summary>
    protected virtual void DoSpecial()
    {
        if (!Net.Dying)
        {
            Net.Dying = true;
            Net.Plant?.DoSpecial();
        }
    }

    /// <summary>
    /// Performs the special behavior on the owning client.
    /// </summary>
    protected virtual void DoSpecial_PlantSide() { }
}