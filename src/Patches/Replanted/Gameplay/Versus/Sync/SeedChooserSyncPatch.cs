#pragma warning disable CS0162

using HarmonyLib;
using Il2Cpp;
using Il2CppReloaded.Gameplay;
using Il2CppSource.Binders;
using ReplantedOnline.Exceptions;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Network.Replanted.Client.Routing.Rpc;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Sync;

[HarmonyPatch]
internal static class SeedChooserSyncPatch
{
    [HarmonyPatch(typeof(SeedChooserScreen), nameof(SeedChooserScreen.ClickedSeedInChooser))]
    [HarmonyPrefix]
    private static bool SeedChooserScreen_AddChosenSeedToBank_Prefix(SeedChooserScreen __instance, ChosenSeed theChosenSeed, int playerIndex)
    {
        if (ReplantedLobby.AmInLobby() && ReplantedLobby.LobbyData.TryGet(out var lobbyData))
        {
            if (!lobbyData.AllClientsReady())
                return false;

            if (theChosenSeed.mSeedState != ChosenSeedState.SeedInChooser)
                return false;

            NetworkManager.Rpc<ChooseSeedRpc>.Singleton.Send(theChosenSeed);
            __instance.ClickedSeedInChooserOriginal(theChosenSeed, playerIndex);

            if (ReplantedOnlineMod.ModInfo.DEBUG && !ReplantedLobby.IsOffline())
            {
                if (ReplantedLobby.GetLobbyClientCount() == 1)
                {
                    var seedChooserVSSwap = UnityEngine.Object.FindObjectOfType<SeedChooserVSSwap>();
                    seedChooserVSSwap.playerTurn = 0;
                    seedChooserVSSwap.GetComponent<VersusChooserSwapBinder>().PlayerTurn = 0;

                    if (VersusState.AmPlantSide)
                    {
                        Instances.GameplayActivity.VersusMode.Phase = VersusPhase.ChoosePlantPacket;
                    }
                    else
                    {
                        Instances.GameplayActivity.VersusMode.Phase = VersusPhase.ChooseZombiePacket;
                    }
                }
            }

            // Fully prevent the original method from running, due to using reverse patche to call the original method instead of the prefix
            throw new SilentPatchException();
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(SeedChooserScreen), nameof(SeedChooserScreen.ClickedSeedInChooser))]
    internal static void ClickedSeedInChooserOriginal(this SeedChooserScreen __instance, ChosenSeed theChosenSeed, int playerIndex)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }
}