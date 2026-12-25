using HarmonyLib;
using Il2CppReloaded.Gameplay;
using Il2CppReloaded.Services;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;

namespace ReplantedOnline.Patches.Replanted.Client.Services;

[HarmonyPatch]
internal static class AudioServicePatch
{
    [HarmonyPatch(typeof(AudioService), nameof(AudioService.PlayFoley), [typeof(FoleyType)])]
    [HarmonyPrefix]
    private static bool AudioService_PlaySample_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (VersusState.VersusPhase is VersusPhase.Gameplay && VersusState.IsInPreCountDown)
            {
                // Prevent jalapeno foley from playing in ChinaJalapenoNetworkComponent.cs
                return false;
            }
        }

        return true;
    }
}
