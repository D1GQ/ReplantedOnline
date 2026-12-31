using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus;

[HarmonyPatch]
internal static class BoardPatch
{
    [HarmonyPatch(typeof(Board), nameof(Board.InitLawnMowers))]
    [HarmonyPrefix]
    private static bool Board_InitLawnMowers_Prefix(Board __instance)
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (VersusState.ArenaSynced == ArenaType.China)
            {
                if (ReplantedLobby.AmLobbyHost())
                {
                    for (int row = 0; row < __instance.GetNumRows(); row++)
                    {
                        SeedPacketDefinitions.SpawnPlant(SeedType.Jalapeno, -1, row, SpawnType.ChinaJalapeno, true);
                    }
                }

                return false;
            }

            // Always initialize lawn mowers.
            if (__instance.m_lawnMowers.Count == 0)
            {
                for (int row = 0; row < __instance.GetNumRows(); row++)
                {
                    var lawMower = __instance.m_lawnMowers.DataArrayAlloc();
                    PvZRUtils.LawnMowerInitialize(lawMower, row, __instance.mApp);
                }
            }

            return false;
        }

        return true;
    }

    private static readonly Zombie UnusedZombie = new();

    [HarmonyPatch(typeof(Board), nameof(Board.AddZombieInRow))]
    [HarmonyPrefix]
    private static bool Board_AddZombieInRow_Prefix(ref Zombie __result)
    {
        if (ReplantedLobby.AmInLobby() && VersusState.IsInGameplay)
        {
            // Remove normal zombie spawning from gameplay
            __result = UnusedZombie;
            return false;
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Board), nameof(Board.AddZombieInRow))]
    internal static Zombie AddZombieInRowOriginal(this Board __instance, ZombieType theZombieType, int theRow, int theFromWave, bool shakeBrush = true)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(CutScene), nameof(CutScene.AddFlowerPots))]
    [HarmonyPrefix]
    private static bool CutScene_AddFlowerPots_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Prevent flower pots from spawning, this is handled by the Arena class!
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(Board), nameof(Board.DoPlantingEffects))]
    [HarmonyPrefix]
    private static bool Board_DoPlantingEffects_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Prevent planting effect and sound playing during countdown
            if (VersusState.IsInPreCountDown)
            {
                return false;
            }
        }

        return true;
    }

    [HarmonyPatch(typeof(Board), nameof(Board.AddCoin))]
    [HarmonyPrefix]
    private static bool Board_BoardAddCoin_Prefix(CoinType theCoinType)
    {
        // Only apply these changes when in an online lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (theCoinType is CoinType.Silver or CoinType.Gold or CoinType.Diamond)
            {
                return false;
            }

            if (theCoinType is CoinType.VersusTrophyPlant or CoinType.VersusTrophyZombie)
            {
                return false;
            }

            if (!ReplantedLobby.IsOffline())
            {
                if (theCoinType == CoinType.Sun && (VersusState.AmZombieSide || VersusState.AmSpectator))
                {
                    return false; // Don't allow sun to spawn 
                }
                else if (theCoinType == CoinType.Brain && (VersusState.AmPlantSide || VersusState.AmSpectator))
                {
                    return false; // Don't allow brain to spawn 
                }
            }
        }

        return true;
    }


    [HarmonyPatch(typeof(Board), nameof(Board.CanPlantAt))]
    [HarmonyPrefix]
    private static bool Board_CanPlantAt_Prefix(Board __instance, int theGridX, int theGridY, SeedType theType, ref PlantingReason __result)
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Recreate zombie placement restrictions
            if (Challenge.IsZombieSeedType(theType))
            {
                if (theType == SeedType.ZombieBungee)
                {
                    if (theGridX < 6)
                    {
                        __result = PlantingReason.Ok;
                        return false;
                    }
                    else
                    {
                        __result = PlantingReason.NotHere;
                        return false;
                    }
                }

                if (theGridX < 6)
                {
                    __result = PlantingReason.NotHere;
                    return false;
                }

                if (theType == SeedType.ZombieGravestone)
                {
                    if (__instance.GetVSGravestoneAt(theGridX, theGridY) != null)
                    {
                        __result = PlantingReason.NotHere;
                        return false;
                    }
                }

                __result = PlantingReason.Ok;
                return false;
            }
        }

        return true;
    }

    [HarmonyPatch(typeof(Board), nameof(Board.CanPlantAt))]
    [HarmonyPostfix]
    private static void Board_CanPlantAt_Postfix(int theGridX, int theGridY, SeedType theType, ref PlantingReason __result)
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Custom placement restrictions
            if (!SeedPacketDefinitions.CanPlace(theType, theGridX, theGridY))
            {
                __result = PlantingReason.NotHere;
            }
        }
    }

    [HarmonyPatch(typeof(Board), nameof(Board.AddGraveStones))]
    [HarmonyPrefix]
    private static bool Board_CanAddGraveStoneAt_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Don't spawn gravestones in Night Arena
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(Board), nameof(Board.VacuumCoins))]
    [HarmonyPrefix]
    private static bool Board_VacuumCoins_Prefix(CoinVacuumStyle vacuumStyle)
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Remove ability to collect all coins on the screen!
            if (vacuumStyle == CoinVacuumStyle.GlobalSunOnly)
            {
                return false;
            }
        }

        return true;
    }

    [HarmonyPatch(typeof(Board), nameof(Board.ZombiesWon))]
    [HarmonyPrefix]
    private static bool Board_ZombiesWon_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(Board), nameof(Board.CountZombiesOnScreen))]
    [HarmonyPrefix]
    private static bool Board_CountZombiesOnScreen_Prefix(Board __instance, ref int __result)
    {
        if (ReplantedLobby.AmInLobby())
        {
            int count = 0;
            foreach (var zombie in __instance.m_zombies.EnumerateItems())
            {
                if (zombie.mZombieType.IsGravestoneOrTarget())
                    continue;

                if (!zombie.IsDeadOrDying() && !zombie.mMindControlled && zombie.IsOnBoard())
                {
                    count++;
                }
            }

            __result = count;

            return false;
        }

        return true;
    }
}
