using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Network.Replanted.Client.Routing.Rpc;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Sync;

[HarmonyPatch]
internal static class BoardSyncPatch
{
    [HarmonyPatch(typeof(Board), nameof(Board.AddALadder))]
    [HarmonyPrefix]
    private static bool Board_AddALadder_Prefix(int theGridX, int theGridY)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide) return false;

            NetworkManager.Rpc<AddLadderRpc>.Singleton.Send(theGridX, theGridY);
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Board), nameof(Board.AddALadder))]
    internal static GridItem AddALadderOriginal(this Board __instance, int theGridX, int theGridY)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }
}