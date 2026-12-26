using HarmonyLib;
using Il2Cpp;
using Il2CppReloaded.TreeStateActivities;
using Il2CppSource.TreeStateActivities;
using ReplantedOnline.Network.Replanted.Client;

namespace ReplantedOnline.Patches.Replanted.Client.Activities;

[HarmonyPatch]
internal static class PauseActivityPatch
{
    [HarmonyPatch(typeof(PauseGameActivity), nameof(PauseGameActivity.ActiveStarted))]
    [HarmonyPatch(typeof(PauseMusicActivity), nameof(PauseMusicActivity.ActiveStarted))]
    [HarmonyPatch(typeof(PauseGameActivity), nameof(PauseGameActivity.InactiveStarted))]
    [HarmonyPatch(typeof(PauseMusicActivity), nameof(PauseMusicActivity.InactiveStarted))]
    [HarmonyPatch(typeof(TransitionWhenFocusLostActivity), nameof(TransitionWhenFocusLostActivity.OnPlatformFocusChanged))]
    [HarmonyPrefix]
    private static bool Bulk_Pause_Prefix()
    {
        if (ReplantedLobby.AmInOnlineLobby())
        {
            // This prevents the game from being paused in multiplayer contexts
            return false;
        }

        return true;
    }
}