using MelonLoader;
using ReplantedOnline.Api;
using ReplantedOnline.Data;
using ReplantedOnline.Managers.Modded;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded;
using ReplantedOnline.Modules.Replanted;
using ReplantedOnline.Modules.Replanted.Panel;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Modules.Unity;
using ReplantedOnline.MonoScripts.Modded;
using ReplantedOnline.MonoScripts.Unity;
using ReplantedOnline.Network.Discord;
using ReplantedOnline.Network.Github;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Object;
using ReplantedOnline.Patches;
using ReplantedOnline.Utilities.MelonLoader;
using UnityEngine;

namespace ReplantedOnline;

/// <summary>
/// The main class for the Replanted Online mod.
/// </summary>
public partial class ReplantedOnlineMod : MelonMod
{
    internal static MelonLogger.Instance Logger { get; } = new(ModInfo.MOD_NAME.Replace(" ", ""),
        MelonLoader.Logging.ColorARGB.FromArgb(ModInfo.ModColor.R, ModInfo.ModColor.G, ModInfo.ModColor.B));
    internal static MelonLogger.Instance DebugLogger { get; } = new(ModInfo.MOD_NAME.Replace(" ", "") + "Debug",
        MelonLoader.Logging.ColorARGB.FromArgb(ModInfo.ModColor.R, ModInfo.ModColor.G, ModInfo.ModColor.B));

    internal static bool LoadFailed { get; private set; }

    internal ReplantedOnlineMod()
    {
        bool hasVer = false;
        foreach (var ver in ModInfo.Replanted.SUPPORTED_VERSIONS.Split(", "))
        {
            if (TextHandler.CheckWildcardPrefix(Application.version, ver))
            {
                hasVer = true;
                break;
            }
        }

        if (!hasVer)
        {
            Logger.Error(typeof(ReplantedOnlineMod), $"Replanted Online v{ModInfo.MOD_VERSION_FORMATTED} does not support Plants vs. Zombies: Replanted v{Application.version}");
            LoadFailed = true;
        }
    }

    /// <inheritdoc/>
    public override void OnInitializeMelon()
    {
        if (LoadFailed == true)
            return;

        try
        {
            var bloomEngineMod = RegisteredMelons.FirstOrDefault(m => m.Info.Name == ModInfo.BloomEngine.BLOOM_ENGINE_NAME);

            if (bloomEngineMod != null)
            {
                bool hasVer = false;
                foreach (var ver in ModInfo.BloomEngine.SUPPORTED_VERSIONS.Split(", "))
                {
                    if (TextHandler.CheckWildcardPrefix(bloomEngineMod.Info.Version, ver))
                    {
                        hasVer = true;
                        break;
                    }
                }

                if (!hasVer)
                {
                    Logger.BigError(typeof(ReplantedOnlineMod), $"Replanted Online v{ModInfo.MOD_VERSION_FORMATTED} does not support BloomEngine v{bloomEngineMod.Info.Version}" +
                        $"\nPlease download one of the supported versions of BloomEngine: {ModInfo.BloomEngine.SUPPORTED_VERSIONS}");
                    LoadFailed = true;
                    return;
                }
            }
            else
            {
                Logger.BigError(typeof(ReplantedOnlineMod), $"Replanted Online requires BloomEngine to be installed!" +
                    $"\nPlease download one of the supported versions of BloomEngine: {ModInfo.BloomEngine.SUPPORTED_VERSIONS}");
                LoadFailed = true;
                return;
            }

            if (!PatchManager.PatchAll())
            {
                LoadFailed = true;
                return;
            }

            if (!ReplantedOnlineApi.TryRegisterMod(this, out _))
            {
                LoadFailed = true;
                return;
            }

            Assets.PreloadAssets();
            DataManager.Initialize();
            LocalizationManager.Initialize();
            NetworkObject.InitializePrefabs();
            BloomEngineManager.InitializeBloom(this);
            MonoSingleton<InfoDisplay>.CreateInstance();
            MonoSingleton<GithubAPI>.CreateInstance();
            MonoSingleton<GithubAPI>.Instance.Connect();
            MonoSingleton<MainThreadDispatcher>.CreateInstance();
            AudioManager.Initialize();
            DiscordManager.Initialize();
            Application.runInBackground = true;
        }
        catch (Exception ex)
        {
            LoadFailed = true;
            Logger.BigError(typeof(ReplantedOnlineMod), ex.ToString());
        }
    }

    /// <inheritdoc/>
    public override void OnLateInitializeMelon()
    {
        if (LoadFailed == true)
            return;

        if (!PatchManager.PatchAllLate())
        {
            LoadFailed = true;
        }
    }

    private static void OnInitializeMainMenu()
    {
        if (LoadFailed == true)
            return;

        try
        {
            LevelEntries.Initialize();
            SeedPacketDefinitions.Initialize();
            ContentManager.Initialize();
            ReplantedLobby.Initialize();
            DiscordManager.ReadyToJoin();
        }
        catch (Exception ex)
        {
            LoadFailed = true;
            Logger.BigError(typeof(ReplantedOnlineMod), ex.ToString());
        }
    }

    /// <inheritdoc/>
    public override void OnUpdate()
    {
        if (LoadFailed == true)
            return;

        if (!loaded)
            return;

        InputManager.Update();
        PatchManager.UpdatePatchs();
        DiscordManager.Update();
        LobbyCodePanel.ValidateText();
        DirectIpPanel.ValidateText();
    }

    /// <inheritdoc/>
    public override void OnApplicationQuit()
    {
        if (ReplantedLobby.AmInLobby())
        {
            ReplantedLobby.LeaveLobby();
        }

        DiscordManager.Dispose();
    }

    // Delayed initialized for BootStrap sequence...
    // For some reason the game likes to occasionally black screen if not delayed ¯\_(ツ)_/¯
    private bool loaded;

    /// <inheritdoc/>
    public override void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
        if (sceneName == "Frontend")
        {
            // If the game some how goes to main menu while in the lobby leave it
            if (ReplantedLobby.AmInLobby())
            {
                ReplantedLobby.LeaveLobby();
            }

            if (loaded)
                return;

            loaded = true;
            OnInitializeMainMenu();
        }
    }

    internal static readonly HashSet<string> AuthorizedMods = [ModInfo.MOD_NAME, ModInfo.BloomEngine.BLOOM_ENGINE_NAME];

    internal static bool HasUnauthorizedMod(out MelonMod melonMod)
    {
#if DEBUG
        melonMod = null!;
        return false;
#else
        foreach (var mod in RegisteredMelons)
        {
            if (!AuthorizedMods.Contains(mod.Info.Name))
            {
                melonMod = mod;
                return true;
            }
        }

        melonMod = null!;
        return false;
#endif
    }
}