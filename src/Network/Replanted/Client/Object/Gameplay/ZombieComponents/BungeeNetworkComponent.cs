using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Network;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.ZombieComponents;

/// <inheritdoc/>
[RegisterNetworkComponent(ZombieType.Bungee)]
internal sealed class BungeeNetworkComponent : ZombieNetworkComponent
{
    private bool _isDiving;
    private bool _isTakingPlant;
    public sealed override void OnUpdate(Zombie zombie)
    {
        SeedPacketDefinitions.SetBungeeRenderOrder(zombie);

        if (Net.AmOwner)
        {
            if (zombie.mZombiePhase == ZombiePhase.BungeeDivingScreaming)
            {
                if (!_isDiving)
                {
                    _isDiving = true;
                    RpcDive();
                }
            }
            else if (zombie.mZombiePhase == ZombiePhase.BungeeAtBottom)
            {
                if (zombie.mPhaseCounter < 10 && !_isTakingPlant)
                {
                    _isTakingPlant = true;
                    RpcTakePlant();
                    Net.DespawnAndDestroyWhenNullOrDead(true);
                }
            }
        }
        else
        {
            if (zombie.mZombiePhase == ZombiePhase.BungeeDiving)
            {
                if (!_isDiving)
                {
                    zombie.mPhaseCounter = int.MaxValue;
                }
            }
            else if (zombie.mZombiePhase == ZombiePhase.BungeeAtBottom)
            {
                if (!_isTakingPlant)
                {
                    zombie.mPhaseCounter = int.MaxValue;
                }
            }
            else if (zombie.mAltitude > 500 && !Net.IsReadyToDespawn)
            {
                Net.IsReadyToDespawn = true;
            }
        }
    }

    [MethodRpc(LocalExecution.None)]
    private void RpcDive()
    {
        _isDiving = true;
        Net.Zombie?.mPhaseCounter = 0;
    }

    [MethodRpc(LocalExecution.None)]
    private void RpcTakePlant()
    {
        _isTakingPlant = true;
        Net.Zombie?.mPhaseCounter = 0;
    }
}
