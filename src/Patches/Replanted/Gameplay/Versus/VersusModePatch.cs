using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Network.Replanted.Client;
using UnityEngine;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus;

[HarmonyPatch]
internal static class VersusModePatch
{
    [HarmonyPatch(typeof(VersusMode), nameof(VersusMode.UpdateGameplay))]
    [HarmonyPrefix]
    private static void VersusMode_UpdateGameplay_Prefix(VersusMode __instance, ref float __state)
    {
        if (ReplantedLobby.LobbyData.TryGet(out var lobbyData) &&
            lobbyData.CurrentArena.TryGet(out var arena) &&
            lobbyData.CurrentGamemode.TryGet(out var gamemode) &&
            __instance.m_gameplayInitialized == false)
        {
            __instance.m_gameplayInitialized = true;
            __instance.m_versusTime = -ReplantedOnlineMod.Constants.Reloaded.VERSUS_PRECOUNTDOWN_TIME;
            arena.InitializeArena(__instance);
            gamemode.OnGameplayStart(__instance);
            VersusGameplayManager.OnStart(__instance);
        }

        __state = __instance.m_versusTime;
    }

    [HarmonyPatch(typeof(VersusMode), nameof(VersusMode.UpdateGameplay))]
    [HarmonyPostfix]
    private static void VersusMode_UpdateGameplay_Postfix(VersusMode __instance, float __state)
    {
        if (ReplantedLobby.LobbyData.TryGet(out var lobbyData) &&
            lobbyData.CurrentArena.TryGet(out var arena) &&
            lobbyData.CurrentGamemode.TryGet(out var gamemode))
        {
            __instance.ZombieLife = VersusGameplayManager.ZombieLife;

            VersusGameplayManager.SyncVersusStates(__instance, __state, __instance.m_versusTime);
            VersusGameplayManager.Update(__instance);
            arena.UpdateArena(__instance);
            gamemode.UpdateGameplay(__instance);
        }
    }

    [HarmonyPatch(typeof(VersusMode), nameof(VersusMode.UpdateWin))]
    [HarmonyPatch(typeof(VersusMode), nameof(VersusMode.InitializeWin))]
    [HarmonyPrefix]
    private static bool VersusMode_Win_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(VersusMode), nameof(VersusMode.SetFocus))]
    [HarmonyPrefix]
    private static bool VersusMode_SetFocus_Prefix()
    {
        if (ReplantedLobby.AmInLobby())
        {
            return false;
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(VersusMode), nameof(VersusMode.SetFocus))]
    internal static void SetFocusOriginal(this VersusMode __instance, GameObject focusTarget, Vector3 focusOffset)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }
}
