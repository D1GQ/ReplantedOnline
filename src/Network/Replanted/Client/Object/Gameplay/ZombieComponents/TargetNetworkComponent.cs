using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;
using UnityEngine;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.ZombieComponents;

/// <inheritdoc/>
[RegisterNetworkComponent(ZombieType.Target)]
internal sealed class TargetNetworkComponent : ZombieNetworkComponent
{
    private Vector3 _lastPos;
    private bool _hasDead;
    public sealed override void OnUpdate(Zombie zombie)
    {
        if (zombie.mController == null)
            return;

        _lastPos = zombie.mController.transform.position;
    }

    public sealed override void OnDeath(Zombie? zombie, DeathReason deathReason)
    {
        if (zombie == null)
            return;

        if (ReplantedLobby.LobbyData == null)
            return;

        if (deathReason != DeathReason.Normal)
            return;

        if (_hasDead)
            return;

        _hasDead = true;

        VersusGameplayManager.ZombieLife--;

        if (VersusGameplayManager.ZombieLife == 0)
        {
            VersusGameplayManager.EndGame(_lastPos, PlayerTeam.Plants);
        }
    }
}
