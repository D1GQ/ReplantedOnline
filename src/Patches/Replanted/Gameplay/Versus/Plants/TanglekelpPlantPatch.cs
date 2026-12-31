using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Plants;

[HarmonyPatch]
internal static class TanglekelpPlantPatch
{
    [HarmonyPatch(typeof(Plant), nameof(Plant.FindTargetZombie))]
    [HarmonyPostfix]
    private static void Plant_FindTargetZombie_Postfix(Plant __instance, ref Zombie? __result)
    {
        if (__instance.mSeedType != SeedType.Tanglekelp)
            return;

        // Check if we're in an online multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            var plantNetworked = __instance.GetNetworked();
            if (plantNetworked != null)
            {
                if (VersusState.AmSynchronizeSide)
                {
                    Zombie? targetZombie = null;
                    foreach (var zombie in __instance.mBoard.m_zombies.EnumerateItems())
                    {
                        if (zombie.mZombieType.IsGravestoneOrTarget()) continue;
                        if (__instance.mRow != zombie.mRow) continue;

                        var plantAttackRect = __instance.GetPlantAttackRect(PlantWeapon.Primary);
                        var zombieRect = zombie.GetZombieRect();
                        if (Common.GetRectOverlap(ref plantAttackRect, ref zombieRect) > 0)
                        {
                            targetZombie = zombie;
                            break;
                        }
                    }

                    if (targetZombie != null && !targetZombie.IsTangleKelpTarget())
                    {
                        __result = targetZombie;
                        if (plantNetworked.Target == null)
                        {
                            plantNetworked.Target = targetZombie;
                            plantNetworked.RpcSetZombieTarget(targetZombie);
                        }

                        return;
                    }
                }
                else
                {
                    __result = plantNetworked.Target;
                    return;
                }
            }

            __result = null;
        }
    }
}
