using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Plants;

[HarmonyPatch]
internal static class MagnetshroomPlantPatch
{
    [HarmonyPatch(typeof(Plant), nameof(Plant.MagnetShroomAttactItem))]
    [HarmonyPrefix]
    private static bool Plant_MagnetShroomAttactItem_Prefix(Plant __instance, ref Zombie theZombie)
    {
        if (__instance.mSeedType != SeedType.Magnetshroom) return true;

        // Check if we're in an online multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            var plantNetworked = __instance.GetNetworked();

            if (plantNetworked != null)
            {
                if (VersusState.AmSynchronizeSide)
                {
                    if (theZombie != null)
                    {
                        // Send network message to tell other players about the magnet shroom target
                        if (plantNetworked.Target != theZombie)
                        {
                            plantNetworked.Target = theZombie;
                            plantNetworked.RpcSetZombieTarget(theZombie);
                        }
                    }
                }
                else
                {
                    return false;
                }
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Plant), nameof(Plant.MagnetShroomAttactItem))]
    internal static void MagnetShroomAttactItemOriginal(this Plant __instance, Zombie theZombie)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }
}
