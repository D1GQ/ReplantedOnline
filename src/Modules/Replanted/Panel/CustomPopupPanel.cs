using BloomEngine.Extensions;
using Il2CppTekly.PanelViews;
using Il2CppTMPro;
using ReplantedOnline.Managers.Modded;
using ReplantedOnline.Utilities.Unity;
using UnityEngine.UI;

namespace ReplantedOnline.Modules.Replanted.Panel;

/// <summary>
/// Provides a custom popup dialog system for Replanted Online mod.
/// </summary>
internal static class CustomPopupPanel
{
    private static PanelView Panel = default!;
    private static TextMeshProUGUI HeaderText = default!;
    private static TextMeshProUGUI Text = default!;
    private static TextMeshProUGUI LabelText = default!;
    private static bool HasInit;

    /// <summary>
    /// Initializes the popup system by creating a custom popup panel from an existing template.
    /// </summary>
    /// <param name="globalPanels">The PanelViewContainer that contains the base panel template to clone from.</param>
    internal static void Init(PanelViewContainer globalPanels)
    {
        if (HasInit)
            return;

        HasInit = true;

        Panel = UnityEngine.Object.Instantiate(globalPanels.transform.Find("P_PopUpMessage02").GetComponentInChildren<PanelView>(true), globalPanels.transform);
        Panel.name = "P_PopUpReplantedOnline";
        Panel.m_id = "rPopup";
        Panel.gameObject.DestroyAllTextLocalizers();

        // Find and store reference to the header text component
        HeaderText = Panel.transform.Find("Canvas/Layout/Center/Window/HeaderText").GetComponentInChildren<TextMeshProUGUI>(true);
        HeaderText.gameObject.DestroyAllBinders();

        // Find and store reference to the subheading text component
        Text = Panel.transform.Find("Canvas/Layout/Center/Window/SubheadingText").GetComponentInChildren<TextMeshProUGUI>(true);
        Text.gameObject.DestroyAllBinders();

        // Find the OK button in the panel hierarchy
        var button = Panel.transform.Find("Canvas/Layout/Center/Window/Buttons/P_BacicButton_Ok").GetComponentInChildren<Button>(true);
        button.gameObject.DestroyAllBinders();
        button.gameObject.SetActive(true);

        // Find and store reference to the button's label text
        LabelText = button.transform.Find("Label").GetComponentInChildren<TextMeshProUGUI>(true);
        LabelText.SetText(string.Empty);

        // Set up new click handler for the button
        button.onClick = new();
        button.onClick.AddListener(() =>
        {
            SetButtonLabel(string.Empty);
            Hide();
        });
    }

    /// <summary>
    /// Sets the text label for the popup's confirmation button.
    /// </summary>
    /// <param name="label">The text to display on the button. If empty, defaults to "Ok" when shown.</param>
    internal static void SetButtonLabel(string label)
    {
        if (!HasInit)
            return;

        LabelText?.SetText(label);
    }

    /// <summary>
    /// Displays the popup with localized header and formatted text content.
    /// </summary>
    /// <param name="headerKey">The localization key for the main header/title text.</param>
    /// <param name="textKey">The localization key for the body/subtext content.</param>
    /// <param name="textFormat">An array of objects to format the localized text with.</param>
    internal static void ShowLocalized(string headerKey, string textKey, params string[] textFormat)
    {
        if (!HasInit)
            return;

        if (LabelText?.text == string.Empty)
        {
            LabelText?.SetText(LocalizationManager.GetLocalization("$BUTTON_OK"));
        }
        Panel?.gameObject?.SetActive(true);
        HeaderText?.SetText(LocalizationManager.GetLocalization(headerKey));
        Text?.SetText(LocalizationManager.GetLocalizationFormatted(textKey, textFormat));
    }

    /// <summary>
    /// Hides the popup and clears all text content.
    /// </summary>
    internal static void Hide()
    {
        if (!HasInit)
            return;

        Panel?.gameObject.SetActive(false);
        HeaderText?.SetText(string.Empty);
        Text?.SetText(string.Empty);
    }
}