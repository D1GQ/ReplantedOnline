using HarmonyLib;
using Il2CppReloaded;
using Il2CppReloaded.DataModels;
using Il2CppReloaded.Gameplay;
using Il2CppReloaded.TreeStateActivities;
using Il2CppSource.Controllers;
using Il2CppTekly.DataModels.Models;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Structs.Replanted;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Patches.Replanted.Gameplay.UI;

[HarmonyPatch]
internal static class SeedBankPatch
{
    [HarmonyPatch(typeof(SeedBank), nameof(SeedBank.UpdateWidth))]
    [HarmonyPrefix]
    private static bool Board_UpdateWidth_Prefix(SeedBank __instance)
    {
        if (ReplantedLobby.AmInLobby() && ReplantedLobby.LobbyData.TryGet(out var lobbyData) &&
            lobbyData.CurrentArena.TryGet(out var arena))
        {
            var team = __instance.GetSeedBankTeam();
            switch (team)
            {
                case PlayerTeam.Plants:
                    __instance.mNumPackets = arena.QuickPlayPlants.PacketCount;
                    break;
                case PlayerTeam.Zombies:
                    __instance.mNumPackets = arena.QuickPlayZombies.PacketCount;
                    break;
                default:
                    __instance.mNumPackets = 0;
                    break;
            }
            __instance.mWidth = __instance.mBoard.GetSeedBankExtraWidth() + 446;

            for (int i = 0; i < __instance.mNumPackets; i++)
            {
                __instance.mSeedPackets[i].mX = __instance.mBoard.GetSeedPacketPositionX(i, __instance.mNumPackets);
            }

            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(SeedBank), nameof(SeedBank.GetPacketCount))]
    [HarmonyPrefix]
    private static bool SeedBank_GetPacketCount_Prefix(SeedBank __instance, ref int __result)
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Work around hard coded required seeds in seedbank to start game
            int inBank = 0;
            foreach (var seedPacket in __instance.SeedPackets)
            {
                if (seedPacket.mPacketType != SeedType.None)
                {
                    inBank++;
                }
            }

            __result = inBank - (__instance.mNumPackets - VersusMode.k_numPackets);

            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(SeedBankDataModel), nameof(SeedBankDataModel.UpdateEntries))]
    [HarmonyPostfix]
    private static void SeedBankDataModel_UpdateEntries_Postfix(SeedBankDataModel __instance)
    {
        if (ReplantedLobby.AmInLobby())
        {
            // Fix custom seed packets not being selectable on keyboard and mouse
            var refList = __instance.m_entriesModel.Models.Cast<Il2CppSystem.Collections.Generic.List<ModelReference>>();
            foreach (var modelRef in refList)
            {
                var seedBankEntry = modelRef.Model.Cast<SeedBankEntryModel>();
                var trigger = new Il2CppTekly.Common.Observables.Triggerable<ButtonModel>();
                seedBankEntry.m_activateButtonModel.m_activated = trigger;
                trigger.Subscribe((Action<ButtonModel>)(buttom =>
                {
                    if (__instance.SeedBankPlayerIndex != ReplantedOnlineMod.Constants.Reloaded.LOCAL_PLAYER_INDEX)
                        return;

                    if (!seedBankEntry.CanAfford())
                        return;

                    if (!seedBankEntry.m_seedPacket.CanPickUp())
                        return;

                    seedBankEntry.m_seedPacket.mBoard.RefreshSeedPacketFromCursor(__instance.SeedBankPlayerIndex);
                    seedBankEntry.m_seedPacket.mBoard.ClearCursor(false, __instance.SeedBankPlayerIndex);
                    seedBankEntry.m_seedPacket.Activated(__instance.SeedBankPlayerIndex, false);
                    seedBankEntry.m_seedPacket.mFlashReady = false;
                }));
            }
        }
    }

    [HarmonyPatch(typeof(ButtonAudio), nameof(ButtonAudio.OnEnable))]
    [HarmonyPostfix]
    private static void ButtonAudio_OnEnable_Postfix(ButtonAudio __instance)
    {
        // Remove duplicate seedpacket sound 
        if (__instance.gameObject.name == "SeedBackground")
        {
            __instance.enabled = false;
        }
    }

    [HarmonyPatch(typeof(SeedPacket), nameof(SeedPacket.Update))]
    [HarmonyPrefix]
    private static void SeedPacket_Update_Prefix(SeedPacket __instance, ref int __state)
    {
        __state = __instance.mRefreshTime;
    }

    [HarmonyPatch(typeof(SeedPacket), nameof(SeedPacket.Update))]
    [HarmonyPostfix]
    private static void SeedPacket_Update_Postfix(SeedPacket __instance, int __state)
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (__instance.mRefreshTime != __state)
            {
                __instance.mRefreshTime = VersusGameplayManager.GetSeedPacketRefreshTime(__instance.mPacketType);
            }
        }
    }

    [HarmonyPatch(typeof(GameplayActivity), nameof(GameplayActivity.CreatePreviewController), [typeof(SeedType), typeof(ReloadedObject)])]
    [HarmonyPostfix]
    private static void GameplayActivity_CreatePreviewController_Postfix(GameplayActivity __instance, SeedType seedType, ref PreviewController __result)
    {
        CustomSeedType customSeedType = seedType;
        if (customSeedType.IsValid())
        {
            if (!customSeedType.HasValidZombieType())
            {
                __result.Set(seedType);
            }
            else
            {
                ZombieType zombieType = customSeedType;

                __result.Set(zombieType);
            }

            __result.m_visualOffset = __instance.m_dataService.GetPlantDefinition(seedType).PreviewSpriteOffset;
        }
    }

    [HarmonyPatch(typeof(PreviewController), nameof(PreviewController.Set), [typeof(SeedType)])]
    [HarmonyPostfix]
    private static void PreviewController_Set_Postfix(PreviewController __instance, SeedType seedPacket)
    {
        var definition = Instances.GameplayActivity.m_dataService.GetPlantDefinition(seedPacket);
        __instance.m_scale = definition.PreviewSpriteScale;
    }

    [HarmonyPatch(typeof(PreviewController), nameof(PreviewController.Set), [typeof(ZombieType)])]
    [HarmonyPostfix]
    private static void PreviewController_Set_Postfix(PreviewController __instance, ZombieType zombieType)
    {
        var seedType = PvZRUtils.ZombieTypeToIZombieSeedType(zombieType);
        if (seedType != SeedType.None)
        {
            var definition = Instances.GameplayActivity.m_dataService.GetPlantDefinition(seedType);
            __instance.m_scale = definition.PreviewSpriteScale;
        }
    }
}
