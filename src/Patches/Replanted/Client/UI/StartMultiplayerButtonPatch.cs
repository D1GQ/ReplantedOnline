using HarmonyLib;
using Il2CppSource.Binders;
using Il2CppTMPro;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Modules.Replanted.Panel;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Routing.Transport;
using ReplantedOnline.Utilities.Unity;
using UnityEngine.UI;

namespace ReplantedOnline.Patches.Replanted.Client.UI;

[HarmonyPatch]
internal static class StartMultiplayerButtonPatch
{
    [HarmonyPatch(typeof(StartMultiplayerButton), nameof(StartMultiplayerButton.Awake))]
    [HarmonyPrefix]
    private static void StartMultiplayerButton_Awake_Postfix(StartMultiplayerButton __instance)
    {
        // Get references to button and text components
        var button = __instance.GetComponentInChildren<Button>(true);
        var texts = __instance.GetComponentsInChildren<TextMeshProUGUI>(true);

        // Check if this is the "VS Button" (Join button) or Host button
        if (__instance.gameObject.name == "CoopVS_VS_Button")
        {
            // Update all text elements to say "Join"
            foreach (var textComp in texts)
            {
                textComp.SetTextLocalizer("$BUTTON_JOIN");
            }

            // Set up button click handler
            if (button != null)
            {
                button.onClick = new();
                button.onClick.AddListener((Action)(() =>
                {
                    __instance._onButtonClicked();
                }));
            }
        }
        else
        {
            // Update all text elements to say "Host"
            foreach (var textComp in texts)
            {
                textComp.SetTextLocalizer("$BUTTON_HOST");
            }

            // Set up button click handler
            if (button != null)
            {
                button.onClick = new();
                button.onClick.AddListener((Action)(() =>
                {
                    __instance._onButtonClicked();
                }));
            }
        }
    }

    [HarmonyPatch(typeof(StartMultiplayerButton), nameof(StartMultiplayerButton._onButtonClicked))]
    [HarmonyPrefix]
    private static bool StartMultiplayerButton_OnButtonClicked_Prefix(StartMultiplayerButton __instance)
    {
        if (ReplantedOnlineMod.HasUnauthorizedMod(out var mod))
        {
            CustomPopupPanel.ShowLocalized("$POPUP_HEADER_UNAUTHORIZED_MOD", "$POPUP_UNAUTHORIZED_MOD_DETECTED", mod.Info.Name, mod.Info.Version);
            return false;
        }

        // Determine if this is the Host button or Join button
        if (__instance.gameObject.name != "CoopVS_VS_Button")
        {
            // Host button clicked - create a new lobby
            ReplantedLobby.CreateLobby();
        }
        else
        {
            // Join button clicked - show the lobby code input panel
            if (ReplantedLobby.NetworkTransport is ReplantedTransport lanTransport &&
                ReplantedLobby.TransportMode == TransportMode.Lan)
            {
                _ = lanTransport.JoinFirstLanLobby();
            }
            else if (ReplantedLobby.TransportMode == TransportMode.Steam)
            {
                LobbyCodePanel.Show();
            }
            else
            {
                CustomPopupPanel.ShowLocalized("$POPUP_HEADER_WARNING", "$POPUP_DIRECT_IP_JOIN_WARNING");
                DirectIpPanel.Show();
            }
        }

        return false;
    }
}