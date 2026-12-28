#pragma warning disable CS0162

using Il2Cpp;
using Il2CppReloaded.Gameplay;
using Il2CppReloaded.Input;
using Il2CppSource.Binders;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Interfaces.Versus;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.MonoScripts.Modded;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Utilities.Modded;
using System.Collections;

namespace ReplantedOnline.Modules.Replanted.Versus.Gamemodes;

/// <summary>
/// Versus Gamemode that allows the players to choose their seed and zombie packets.
/// </summary>
[RegisterVersusGamemode(VersusGamemodeType.Custom)]
internal sealed class CustomGamemode : IVersusGamemode
{
    /// <inheritdoc/>
    public void OnGameModeStart(VersusMode versusMode)
    {
        if (!ReplantedClientData.LocalClient.TryGet(out var localClient))
            return;

        localClient.Ready.Value = false;
        versusMode.Phase = VersusPhase.ChooseZombiePacket;
        Transitions.ToChooseSeeds();
        CoroutineManager.Instance.StartCoroutine(CoWaitSeedChooserVSSwap());
    }

    /// <inheritdoc/>
    public void OnGameplayStart(VersusMode versusMode) { }

    /// <inheritdoc/>
    public void UpdateGameplay(VersusMode versusMode) { }

    /// <inheritdoc/>
    public void OnGameplayEnd(VersusMode versusMode, PlayerTeam winningTeam) { }

    // Make Zombie have first pick in Custom
    private static IEnumerator CoWaitSeedChooserVSSwap()
    {
        // Wait for SeedChooserVSSwap to exist or exit if not in lobby
        while (UnityEngine.Object.FindObjectOfType<SeedChooserVSSwap>() == null)
        {
            if (!ReplantedLobby.AmInLobby())
            {
                yield break;
            }
            yield return null;
        }

        if (!ReplantedClientData.LocalClient.TryGet(out var localClient))
            yield break;

        PvZRUtils.ClearAllSeedsInAllSeedBacks();
        localClient.Ready.Value = true;

        if (ReplantedLobby.IsOffline())
        {
            SetupTurnOrder();
            yield break;
        }

        if (ReplantedOnlineMod.ModInfo.DEBUG && ReplantedLobby.GetLobbyClientCount() == 1 &&
            ReplantedLobby.LobbyData.TryGet(out var lobbyData))
        {
            if (VersusState.AmPlantSide)
            {
                SetupDebugPlantSide(lobbyData);
            }

            if (VersusState.AmZombieSide)
            {
                SetupDebugZombieSide(lobbyData);
                SetupTurnOrder();
            }
        }
        else
        {
            SetupTurnOrder();
        }
    }

    private static void SetupDebugPlantSide(ReplantedLobbyData lobbyData)
    {
        if (!lobbyData.CurrentArena.TryGet(out var arena))
            return;

        var zombieSeedBankInfo = PvZRUtils.GetZombieSeedBankInfo();
        SeedType[] quickPlayZombies = arena.QuickPlayZombies.SeedTypes;

        for (int i = zombieSeedBankInfo.mSeedsInBank; i < quickPlayZombies.Length; i++)
        {
            zombieSeedBankInfo.AddSeedFromChooser(quickPlayZombies[i]);
        }

        var seedChooserVSSwap = UnityEngine.Object.FindObjectOfType<SeedChooserVSSwap>();
        seedChooserVSSwap.playerTurn = 1;
        seedChooserVSSwap.GetComponent<VersusChooserSwapBinder>().PlayerTurn = 1;
        Instances.GameplayActivity.VersusMode.Phase = VersusPhase.ChoosePlantPacket;

        var versusChooserSwapBinder = seedChooserVSSwap.GetComponent<VersusChooserSwapBinder>();
        var layer = versusChooserSwapBinder.m_player1Input.Cast<IInputNavigationLayer>();
        InputNavigationManager.Instance.RemoveLayer(layer);
    }

    private static void SetupDebugZombieSide(ReplantedLobbyData lobbyData)
    {
        if (!lobbyData.CurrentArena.TryGet(out var arena))
            return;

        var plantSeedBankInfo = PvZRUtils.GetPlantSeedBankInfo();
        SeedType[] quickPlayPlants = arena.QuickPlayPlants.SeedTypes;

        for (int i = plantSeedBankInfo.mSeedsInBank; i < quickPlayPlants.Length; i++)
        {
            plantSeedBankInfo.AddSeedFromChooser(quickPlayPlants[i]);
        }
    }

    private static void SetupTurnOrder()
    {
        var seedChooserVSSwap = UnityEngine.Object.FindObjectOfType<SeedChooserVSSwap>();
        seedChooserVSSwap.swapCanvasOrder();
        seedChooserVSSwap.m_vsSeedChooserAnimator.Play(-160334332, 0, 1f);
        seedChooserVSSwap.playerTurn = 1;

        var versusChooserSwapBinder = seedChooserVSSwap.GetComponent<VersusChooserSwapBinder>();
        versusChooserSwapBinder.PlayerTurn = 1;

        if (VersusState.AmZombieSide)
        {
            seedChooserVSSwap.transform.Find("SeedChooser_Player2/IgnoreInput")?.gameObject.SetActive(false);
            versusChooserSwapBinder.m_player2Input.IgnoreInput1 = false;
            InputNavigationManager.Instance.SetCurrentLayer(versusChooserSwapBinder.m_player2Input.Cast<IInputNavigationLayer>());
            versusChooserSwapBinder.m_player1Input.IgnoreInput1 = true;
        }
        else if (VersusState.AmPlantSide)
        {
            InputNavigationManager.Instance.RemoveLayer(versusChooserSwapBinder.m_player1Input.Cast<IInputNavigationLayer>());
            versusChooserSwapBinder.m_player2Input.IgnoreInput1 = true;
        }
    }
}
