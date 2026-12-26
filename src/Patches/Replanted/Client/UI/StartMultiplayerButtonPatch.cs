using HarmonyLib;
using Il2CppSource.Binders;
using Il2CppTMPro;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Modules.Replanted.Panel;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Routing.Matchmaking;
using ReplantedOnline.Utilities.Unity;
using UnityEngine.UI;

namespace ReplantedOnline.Patches.Replanted.Client.UI;

[HarmonyPatch]
internal static class StartMultiplayerButtonPatch
{
    private static StartMultiplayerButton? _startVsButton;
    private static StartMultiplayerButton? _startCoopButton;

    internal static void UpdateUi()
    {
        if (ReplantedLobby.TransportMode != TransportMode.Offline)
        {
            if (_startVsButton != null)
            {
                var vsTexts = _startVsButton.GetComponentsInChildren<TextMeshProUGUI>(true);

                // Update all text elements to say "Join"
                foreach (var textComp in vsTexts)
                {
                    textComp.SetTextLocalizer("$BUTTON_JOIN");
                }
            }

            if (_startCoopButton != null)
            {
                var coopTexts = _startCoopButton.GetComponentsInChildren<TextMeshProUGUI>(true);

                // Update all text elements to say "Host"
                foreach (var textComp in coopTexts)
                {
                    textComp.SetTextLocalizer("$BUTTON_HOST");
                }

            }
        }
        else
        {
            if (_startVsButton != null)
            {
                var vsTexts = _startVsButton.GetComponentsInChildren<TextMeshProUGUI>(true);

                // Update all text elements to say "Join"
                foreach (var textComp in vsTexts)
                {
                    textComp.SetTextLocalizer("$GENERAL_UI_VERSUS");
                }
            }

            if (_startCoopButton != null)
            {
                var coopTexts = _startCoopButton.GetComponentsInChildren<TextMeshProUGUI>(true);

                // Update all text elements to say "Host"
                foreach (var textComp in coopTexts)
                {
                    textComp.SetTextLocalizer("$GENERAL_UI_COOP");
                }

            }
        }
    }

    [HarmonyPatch(typeof(StartMultiplayerButton), nameof(StartMultiplayerButton.Awake))]
    [HarmonyPrefix]
    private static void StartMultiplayerButton_Awake_Postfix(StartMultiplayerButton __instance)
    {
        // Get references to button and text components
        var button = __instance.GetComponentInChildren<Button>(true);

        // Check if this is the "VS Button" (Join button) or Host button
        if (__instance.gameObject.name == "CoopVS_VS_Button")
        {
            _startVsButton = __instance;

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
            _startCoopButton = __instance;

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

        UpdateUi();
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

        if (ReplantedLobby.TransportMode == TransportMode.Offline)
        {
            if (__instance.gameObject.name == "CoopVS_VS_Button")
            {
                if (!__instance.m_boolModel.Value)
                {
                    __instance._showBlockerDialog();
                    return false;
                }

                ReplantedLobby.CreateLobby();
                return false;
            }

            return true;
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
            if (ReplantedLobby.TransportMode == TransportMode.Lan)
            {
                ReplantedLobby.JoinLobby(new(ReplantedLobbyMatchmaking.FIRST_LAN_KEY, "First Lan"));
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