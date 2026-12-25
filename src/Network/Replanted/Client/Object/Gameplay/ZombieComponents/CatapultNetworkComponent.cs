using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Network;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Modules.Replanted;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.ZombieComponents;

/// <inheritdoc/>
[RegisterNetworkComponent(ZombieType.Catapult)]
internal sealed class CatapultNetworkComponent : ZombieNetworkComponent
{
    private bool _driving;
    internal bool ReadyToFire;
    public sealed override void OnUpdate(Zombie zombie)
    {
        if (Net.AmOwner)
        {
            if (zombie.mZombiePhase == ZombiePhase.ZombieNormal && !_driving)
            {
                _driving = true;
                Net.Target = null;
                RpcDrive();
            }
            else if (zombie.mZombiePhase == ZombiePhase.CatapultLaunching && !ReadyToFire)
            {
                _driving = false;
                ReadyToFire = true;
                Plant plant = zombie.FindCatapultTarget();
                RpcReadyToFire(plant, zombie.mSummonCounter);
            }
            else if (zombie.mZombiePhase == ZombiePhase.CatapultReloading)
            {
                ReadyToFire = false;
            }
        }
        else
        {
            if (_driving)
            {
                _driving = false;
                zombie.mZombiePhase = ZombiePhase.ZombieNormal;
                zombie.mPhaseCounter = 0;
                zombie.mTargetPlantID = PlantID.Null;
                zombie.PlayZombieReanim(Animations.CATAPULT_WALK.Anim, ReanimLoopType.Loop, Animations.CATAPULT_WALK.Blend, Animations.CATAPULT_WALK.Fps);
            }
            else if (ReadyToFire)
            {
                ReadyToFire = false;
                zombie.mPhaseCounter = 300;
                zombie.mZombiePhase = ZombiePhase.CatapultLaunching;
                zombie.PlayZombieReanim(Animations.CATAPULT_SHOOT.Anim, ReanimLoopType.PlayOnceAndHold, Animations.CATAPULT_SHOOT.Blend, Animations.CATAPULT_SHOOT.Fps);
            }

            if (zombie.mZombiePhase == ZombiePhase.CatapultLaunching)
            {
                if (zombie.mPhaseCounter <= 165f)
                {
                    zombie.mZombiePhase = ZombiePhase.CatapultReloading;
                    zombie.mPhaseCounter = int.MaxValue;
                    Net.Target = null;
                    zombie.PlayZombieReanim(Animations.CATAPULT_IDLE.Anim, ReanimLoopType.Loop, Animations.CATAPULT_IDLE.Blend, Animations.CATAPULT_IDLE.Fps);
                }
            }


            if (zombie.mZombiePhase == ZombiePhase.ZombieNormal && zombie.mSummonCounter <= 1)
            {
                zombie.mController.SetImageOverride(Animations.CATAPULT_POLE_OBJECT.Slot, Animations.CATAPULT_POLE_OBJECT.Image);
            }
        }
    }

    [MethodRpc(LocalExecution.None)]
    private void RpcDrive()
    {
        _driving = true;
        Net.Target = null;
    }

    [MethodRpc(LocalExecution.None)]
    private void RpcReadyToFire(Plant target, int summonCounter)
    {
        if (Net.Zombie == null)
            return;

        Net.Target = target;
        Net.Zombie.mSummonCounter = summonCounter;
        ReadyToFire = true;
    }
}