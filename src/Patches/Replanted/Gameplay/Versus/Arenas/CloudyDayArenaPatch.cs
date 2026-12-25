using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Modules.Replanted.Versus.Arenas;
using ReplantedOnline.Network.Replanted.Client;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Arenas;

[HarmonyPatch]
internal static class CloudyDayArenaPatch
{
    [HarmonyPatch(typeof(Plant), nameof(Plant.GetCost))]
    [HarmonyPrefix]
    private static bool Plant_GetCost_Prefix(SeedType theSeedType, ref int __result)
    {
        if (VersusState.ArenaSynced != ArenaType.CloudyDay)
            return true;

        if (ReplantedLobby.AmInLobby())
        {
            if (VersusState.VersusTimeSynced > 30f && CloudyDayArena.IsRaining)
            {
                var definition = Instances.IDataService.GetPlantDefinition(theSeedType);
                if (definition != null)
                {
                    __result = CloudyDayArena.GetCostReduction(theSeedType, definition.m_versusCost);
                    return false;
                }
            }
        }

        return true;
    }

    [HarmonyPatch(typeof(Plant), nameof(Plant.PlantInitialize))]
    [HarmonyPostfix]
    private static void Plant_PlantInitialize_Postfix(Plant __instance)
    {
        if (VersusState.ArenaSynced != ArenaType.CloudyDay)
            return;

        if (ReplantedLobby.AmInLobby())
        {
            if (Plant.IsNocturnal(__instance.mSeedType))
            {
                __instance.SetSleeping(!CloudyDayArena.IsRaining);
            }
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.UpdateGravestone))]
    [HarmonyPriority(Priority.First)]
    [HarmonyPrefix]
    private static bool Zombie_UpdateGravestone_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Stop graves from spawning brains during rain
            if (VersusState.ArenaSynced == ArenaType.CloudyDay && CloudyDayArena.IsRaining)
            {
                return false;
            }
        }

        return true;
    }
}
