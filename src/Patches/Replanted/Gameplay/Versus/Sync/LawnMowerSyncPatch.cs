using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Network.Replanted.Client.Routing.Rpc;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Sync;

[HarmonyPatch]
internal static class LawnMowerSyncPatch
{
    [HarmonyPatch(typeof(LawnMower), nameof(LawnMower.MowZombie))]
    [HarmonyPrefix]
    private static bool LawnMower_MowZombie_Prefix(LawnMower __instance, Zombie theZombie)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide) return false;
            if (theZombie.mZombieType.IsGravestoneOrTarget()) return false;

            NetworkManager.Rpc<LawnMowerAnimationRpc>.Singleton.Send(__instance);

            return true;
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(LawnMower), nameof(LawnMower.MowZombie))]
    internal static void MowZombieOriginal(this LawnMower __instance, Zombie? theZombie)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }
}