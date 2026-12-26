using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using Zombie = Il2CppReloaded.Gameplay.Zombie;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Zombies;

[HarmonyPatch]
internal static class DolphinRiderZombiePatch
{
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.FindPlantTarget))]
    [HarmonyPostfix]
    private static void Zombie_FindPlantTarget_Postfix(Zombie __instance, ZombieAttackType theAttackType, ref Plant? __result)
    {
        if (__instance.mZombieType != ZombieType.DolphinRider)
            return;

        if (theAttackType != ZombieAttackType.Vault)
            return;

        if (ReplantedLobby.AmInLobby())
        {
            if (VersusState.AmSynchronizeSide)
            {
                if (__result != null)
                {
                    if (__result.mSeedType == SeedType.Tanglekelp)
                    {
                        __result = null;
                        return;
                    }
                }
            }
            else
            {
                __result = null;
            }
        }
    }
}