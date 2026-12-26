using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Api;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Sync;

[HarmonyPatch]
internal static class PlantSyncPatch
{
    [HarmonyPatch(typeof(Plant), nameof(Plant.FindTargetAndFire))]
    [HarmonyPrefix]
    private static bool Plant_FindTargetAndFire_Prefix(Plant __instance, int theRow, ref PlantWeapon thePlantWeapon)
    {
        // Check if we're in an online multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (VersusState.AmSynchronizeSide)
            {
                var plantNetworked = __instance.GetNetworked();
                if (plantNetworked != null)
                {
                    thePlantWeapon = plantNetworked.RpcReadyToFire(theRow, thePlantWeapon);
                }
            }
            else
            {
                return false;
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Plant), nameof(Plant.FindTargetAndFire))]
    internal static bool FindTargetAndFireOriginal(this Plant __instance, int theRow, PlantWeapon thePlantWeapon)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Fire))]
    [HarmonyPrefix]
    private static bool Plant_Fire_Prefix(Plant __instance, Zombie theTargetZombie, int theRow, ref PlantWeapon thePlantWeapon)
    {
        // Check if we're in an online multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (VersusState.AmSynchronizeSide)
            {
                var plantNetworked = __instance.GetNetworked();
                if (plantNetworked != null)
                {
                    thePlantWeapon = plantNetworked.RpcFire(theTargetZombie, theRow, thePlantWeapon);
                }
            }
            else
            {
                return false;
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Plant), nameof(Plant.Fire))]
    internal static void FireOriginal(this Plant __instance, Zombie theTargetZombie, int theRow, PlantWeapon thePlantWeapon)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Die))]
    [HarmonyPrefix]
    private static bool Plant_Die_Prefix(Plant __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            var plantNetworked = __instance.GetNetworked();
            if (plantNetworked != null)
            {
                if (VersusState.AmSynchronizeSide)
                {
                    var @event = ReplantedOnlineApi.EventManager.PlantDieEvent.Handle(new(plantNetworked));
                    if (@event.Cancel)
                    {
                        return false;
                    }

                    plantNetworked.RpcDie();
                }
                else
                {
                    if (!plantNetworked.Dying)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Plant), nameof(Plant.Die))]
    internal static void DieOriginal(this Plant __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.Squish))]
    [HarmonyPrefix]
    private static bool Plant_Squish_Prefix(Plant __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide) return false;

            var plantNetworked = __instance.GetNetworked();
            if (plantNetworked != null)
            {
                plantNetworked.RpcSquashPlant();
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Plant), nameof(Plant.Squish))]
    internal static void SquishOriginal(this Plant __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }
}