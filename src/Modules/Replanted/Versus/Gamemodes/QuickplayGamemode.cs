using Il2CppReloaded.Gameplay;
using Il2CppSource.Utils;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Interfaces.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Patches.Replanted.Gameplay.UI;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Modules.Replanted.Versus.Gamemodes;

/// <summary>
/// Versus Gamemode that has preset of seed and zombie packets.
/// </summary>
[RegisterVersusGamemode(VersusGamemodeType.Quickplay)]
internal sealed class QuickplayGamemode : IVersusGamemode
{
    /// <inheritdoc/>
    public void OnGameModeStart(VersusMode versusMode)
    {
        VersusLobbyPatch.VsSideChooser?.gameObject?.SetActive(false);
        versusMode.Phase = VersusPhase.Gameplay;
        StateTransitionUtils.Transition("InGame");
    }

    /// <inheritdoc/>
    public void OnGameplayStart(VersusMode versusMode)
    {
        if (ReplantedLobby.LobbyData.TryGet(out var lobbyData) &&
            lobbyData.CurrentArena.TryGet(out var arena))
        {
            var plantSeedBankInfo = PvZRUtils.GetPlantSeedBankInfo();
            var zombieSeedBankInfo = PvZRUtils.GetZombieSeedBankInfo();
            arena.QuickPlayPlants.SetSeedsInSeedBank(plantSeedBankInfo);
            arena.QuickPlayZombies.SetSeedsInSeedBank(zombieSeedBankInfo);
        }
    }

    /// <inheritdoc/>
    public void UpdateGameplay(VersusMode versusMode) { }

    /// <inheritdoc/>
    public void OnGameplayEnd(VersusMode versusMode, PlayerTeam winningTeam) { }
}
