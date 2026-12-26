using HarmonyLib;
using Il2CppReloaded.Input;
using ReplantedOnline.Network.Replanted.Client;

namespace ReplantedOnline.Patches.Replanted.Client.Services;

[HarmonyPatch]
internal static class InputServicePatch
{
    [HarmonyPatch(typeof(InputService), nameof(InputService.BeginListeningForGuestInputDevice))]
    [HarmonyPrefix]
    private static bool InputService_BeginListeningForGuestInputDevice_Prefix()
    {
        if (ReplantedLobby.AmInOnlineLobby())
        {
            // Prevent second local player from being detected
            return false;
        }

        return true;
    }
}
