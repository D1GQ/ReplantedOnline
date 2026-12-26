using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Utilities.Modded;
using Zombie = Il2CppReloaded.Gameplay.Zombie;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Zombies;

[HarmonyPatch]
internal static class LadderZombiePatch
{
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.FindPlantTarget))]
    [HarmonyPostfix]
    private static void Zombie_FindPlantTarget_Postfix(Zombie __instance, ZombieAttackType theAttackType, ref Plant? __result)
    {
        if (__instance.mZombieType != ZombieType.Ladder)
            return;

        if (theAttackType != ZombieAttackType.Ladder)
            return;

        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide)
            {
                var zombieNetworked = __instance.GetNetworked();
                if (zombieNetworked != null)
                {
                    if (__instance.mZombiePhase == ZombiePhase.LadderCarrying)
                    {
                        // Wait for plant side to find target to place ladder
                        if (zombieNetworked.Target != null)
                        {
                            __result = zombieNetworked.Target;
                        }
                        else
                        {
                            __result = null;
                        }
                    }
                }
            }
        }
    }
}