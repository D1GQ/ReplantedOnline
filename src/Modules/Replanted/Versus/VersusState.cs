using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Modules.Replanted.Versus;

/// <summary>
/// Provides centralized access to versus mode multiplayer state information.
/// </summary>
public static class VersusState
{
    /// <summary>
    /// Gets the current phase of the versus match.
    /// </summary>
    public static VersusPhase VersusPhase => Instances.GameplayActivity?.VersusMode?.Phase ?? VersusPhase.PickSides;

    /// <summary>
    /// Gets the amount of time the game mode has been going on, this vaule is synced between clients.
    /// </summary>
    public static float VersusTimeSynced => Instances.GameplayActivity?.VersusMode?.m_versusTime ?? 0f;

    /// <summary>
    /// Determines if the local player is currently on the zombie team.
    /// </summary>
    public static bool AmZombieSide => ReplantedClientData.LocalClient.Value?.Team == PlayerTeam.Zombies;

    /// <summary>
    /// Determines if the local player is currently on the plant team.
    /// </summary>
    public static bool AmPlantSide => ReplantedClientData.LocalClient.Value?.Team == PlayerTeam.Plants;

    /// <summary>
    /// Determines if the local player is currently spectating..
    /// </summary>
    public static bool AmSpectator => ReplantedClientData.LocalClient.Value?.Team == PlayerTeam.Spectators;

    /// <summary>
    /// Determines if the local player is currently on the team that needs to Synchronize.
    /// </summary>
    public static bool AmSynchronizeSide
    {
        get
        {
            if (ReplantedLobby.IsOffline())
            {
                return true;
            }

            return AmPlantSide;
        }
    }

    /// <summary>
    /// Gets the Steam ID of the player currently assigned to the plant team.
    /// </summary>
    public static ID PlantClientId
    {
        get
        {
            if (ReplantedLobby.IsOffline() && ReplantedLobby.NetworkTransport.TryGet(out var networkTransport))
            {
                return networkTransport.LocalClientId;
            }

            return ReplantedClientData.GetPlantClient()?.ClientId ?? 0;
        }
    }

    /// <summary>
    /// Gets the Steam ID of the player currently assigned to the zombie team.
    /// </summary>
    public static ID ZombieClientId
    {
        get
        {
            if (ReplantedLobby.IsOffline() && ReplantedLobby.NetworkTransport.TryGet(out var networkTransport))
            {
                return networkTransport.LocalClientId;
            }

            return ReplantedClientData.GetZombieClient()?.ClientId ?? 0;
        }
    }

    /// <summary>
    /// Gets the current gamemode type.
    /// </summary>
    public static VersusGamemodeType GamemodeSynced => ReplantedLobby.LobbyData.Value?.GamemodeType ?? default;

    /// <summary>
    /// Gets the current arena type.
    /// </summary>
    public static ArenaType ArenaSynced => ReplantedLobby.LobbyData.Value?.ArenaType.Value ?? ArenaType.Day;

    /// <summary>
    /// Gets when Versus Mode is in its gameplay state.
    /// </summary>
    public static bool IsInGameplay => !IsInCountDown && VersusPhase is VersusPhase.Gameplay or VersusPhase.SuddenDeath;

    /// <summary>
    /// Gets when Versus Mode is in ready, set, plant.
    /// </summary>
    public static bool IsInCountDown => VersusTimeSynced < 0f;

    /// <summary>
    /// Gets when Versus Mode is before ready, set, plant.
    /// </summary>
    public static bool IsInPreCountDown => VersusTimeSynced + ReplantedOnlineMod.Constants.Reloaded.VERSUS_PRECOUNTDOWN_TIME < 1f;
}