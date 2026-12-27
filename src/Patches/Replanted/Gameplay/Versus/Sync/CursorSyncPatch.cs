using HarmonyLib;
using Il2CppReloaded.Gameplay;
using Il2CppReloaded.Input;
using Il2CppReloaded.TreeStateActivities;
using Il2CppSource.Controllers;
using ReplantedOnline.Exceptions;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Network.Replanted.Client.Routing.Rpc;
using ReplantedOnline.Utilities.Modded;
using static Il2CppReloaded.Constants;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Sync;

[HarmonyPatch]
internal static class CursorSyncPatch
{
    // This also works with gamepad
    [HarmonyPatch(typeof(Board), nameof(Board.MouseDownWithTool))]
    [HarmonyPrefix]
    private static bool Board_MouseDownWithTool_Prefix(Board __instance, int x, int y, CursorType theCursorType, int playerIndex)
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmPlantSide && !ReplantedLobby.IsOffline())
                return false;

            if (theCursorType == CursorType.Shovel)
            {
                Plant plant;
                if (Instances.GameplayActivity.InputService.GetPlayer(playerIndex).CurrentControlType == ControlType.MKB)
                {
                    var pos = Instances.GameplayActivity.GetMousePosition();
                    plant = __instance.ToolHitTest((int)pos.x, (int)pos.y, playerIndex);
                }
                else
                {
                    var gridX = Instances.GameplayActivity.Board.PixelToGridXKeepOnBoard(x, y);
                    var gridY = Instances.GameplayActivity.Board.PixelToGridYKeepOnBoard(x, y);
                    plant = __instance.GetTopPlantAt(gridX, gridY, PlantPriority.Any);
                }

                if (plant != null)
                {
                    var plantNetworked = plant.GetNetworked();
                    if (plantNetworked != null)
                    {
                        plantNetworked.RpcShoveled();
                    }
                }

                return false;
            }
        }

        return true;
    }

    [HarmonyPatch(typeof(GamepadCursorController), nameof(GamepadCursorController._onCursorConfirmed))]
    [HarmonyPrefix]
    private static bool GamepadCursorController_OnCursorConfirmed_Prefix(GamepadCursorController __instance)
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Get the type of seed being planted
            var seedType = __instance.Board.GetSeedTypeInCursor(__instance.PlayerIndex);

            // Check if the player is currently holding a plant in their cursor
            if (seedType != SeedType.None)
            {
                // Get the cursor position and convert it to grid coordinates
                var gridX = __instance.m_cursor.m_gridX;
                var gridY = __instance.m_cursor.m_gridY;

                // Check if planting at this position is valid
                if (__instance.Board.CanPlantAt(gridX, gridY, seedType) == PlantingReason.Ok)
                {
                    var seedPacket = __instance.Board.SeedBanks[__instance.PlayerIndex].SeedPackets.FirstOrDefault(packet => packet.mPacketType == seedType);
                    if (seedPacket == null || seedPacket.mRefreshing)
                    {
                        __instance.Board.mApp.PlaySample(Sound.SOUND_BUZZER);
                        throw new SilentPatchException();
                    }

                    // Get the cost of the seed and check if player has enough sun
                    var cost = seedPacket.GetCost();
                    if (__instance.Board.CanTakeSunMoney(cost, __instance.PlayerIndex) && seedPacket.mActive)
                    {
                        // Mark the packet as used and deduct the sun cost
                        seedPacket.mActive = false;
                        seedPacket.mRefreshTime = VersusGameplayManager.GetSeedPacketRefreshTime(seedType);
                        seedPacket.mRefreshing = true;
                        __instance.Board.TakeSunMoney(cost, __instance.PlayerIndex);
                        SeedPacketDefinitions.PlaceSeed(seedType, gridX, gridY, true);
                        NetworkManager.Rpc<SyncSeedPacketRpc>.Singleton.Send(seedType);

                        // Prevent buzzer sound!
                        throw new SilentPatchException();
                    }
                }

                __instance.Board.mApp.PlaySample(Sound.SOUND_BUZZER);
                // Prevent duplicate buzzer sound!
                throw new SilentPatchException();
            }
        }

        return true;
    }

    // Rework planting seeds to support RPCs for K&M
    // This actually took hours to find out what's doing what :(
    [HarmonyPatch(typeof(GameplayActivity), nameof(GameplayActivity.OnMouseDownBG))]
    [HarmonyPrefix]
    private static bool GameplayActivity_OnMouseDownBG_Prefix(GameplayActivity __instance, int playerIndex)
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Get the type of seed being planted
            var seedType = __instance.Board.GetSeedTypeInCursor(playerIndex);

            // Check if the player is currently holding a plant in their cursor
            if (seedType != SeedType.None)
            {
                // Get the mouse position and convert it to grid coordinates
                var pos = Instances.GameplayActivity.GetMousePosition();
                var gridX = Instances.GameplayActivity.Board.PixelToGridXKeepOnBoard(pos.x, pos.y);
                var gridY = Instances.GameplayActivity.Board.PixelToGridYKeepOnBoard(pos.x, pos.y);

                // Check if planting at this position is valid
                if (__instance.Board.CanPlantAt(gridX, gridY, seedType) == PlantingReason.Ok)
                {
                    // Find the seed packet from the seed bank that matches the seed type
                    var seedPacket = __instance.Board.SeedBanks[playerIndex].SeedPackets.FirstOrDefault(packet => packet.mPacketType == seedType);
                    if (seedPacket == null || seedPacket.mRefreshing)
                    {
                        __instance.Board.mApp.PlaySample(Sound.SOUND_BUZZER);
                        throw new SilentPatchException();
                    }

                    // Get the cost of the seed and check if player has enough sun
                    var cost = seedPacket.GetCost();
                    if (__instance.Board.CanTakeSunMoney(cost, playerIndex))
                    {
                        // Mark the packet as used and deduct the sun cost
                        seedPacket.mActive = false;
                        seedPacket.mRefreshTime = VersusGameplayManager.GetSeedPacketRefreshTime(seedType);
                        seedPacket.mRefreshing = true;
                        __instance.Board.TakeSunMoney(cost, playerIndex);
                        __instance.Board.ClearCursor();
                        SeedPacketDefinitions.PlaceSeed(seedType, gridX, gridY, true);
                        NetworkManager.Rpc<SyncSeedPacketRpc>.Singleton.Send(seedType);

                        return false;
                    }
                }

                __instance.Board.mApp.PlaySample(Sound.SOUND_BUZZER);
                // Prevent duplicate buzzer sound!
                throw new SilentPatchException();
            }
        }

        return true;
    }

    [HarmonyPatch(typeof(Board), nameof(Board.MouseDownWithPlant))]
    [HarmonyPrefix]
    private static bool Board_MouseDownWithPlant_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            return false;
        }

        return true;
    }
}