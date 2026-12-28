using Il2CppSteamworks;
using Il2CppSteamworks.Data;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Managers.Modded;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded;
using ReplantedOnline.Modules.Replanted;
using ReplantedOnline.Modules.Replanted.Panel;
using ReplantedOnline.MonoScripts.Modded;
using ReplantedOnline.Network.Discord;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Network.Replanted.Client.Routing.Packet;
using ReplantedOnline.Network.Replanted.Client.Routing.Transport;
using ReplantedOnline.Network.Replanted.Server;
using ReplantedOnline.Patches.Steam;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Utilities.MelonLoader;

namespace ReplantedOnline.Network.Replanted.Client;

/// <summary>
/// Manages Steamworks lobby functionality for ReplantedOnline, handling lobby creation, joining,
/// member management, and P2P connection setup between lobby members.
/// </summary>
internal static class ReplantedLobby
{
    internal const int MAX_LOBBY_SIZE = 2;

    /// <summary>
    /// The LobbyData of the current lobby the player is in, or null if not in a lobby.
    /// </summary>
    internal static readonly NullableVar<ReplantedLobbyData> LobbyData = new();

    /// <summary>
    /// Gets the current network transport implementation for lobby and P2P operations.
    /// </summary>
    internal static readonly NullableVar<INetworkTransport> NetworkTransport = new();

    /// <summary>
    /// Gets the current transport mode being used for network communication.
    /// </summary>
    internal static TransportMode TransportMode { get; private set; } = (TransportMode)int.MinValue;

    /// <summary>
    /// Sets the network transport mode based on the provided mode.
    /// </summary>
    /// <param name="mode">The transport mode to set.</param>
    internal static void SetTransportMode(TransportMode mode)
    {
        if (TransportMode == mode)
            return;

        if (NetworkTransport.TryGet(out var networkTransport))
        {
            networkTransport.Dispose();
            NetworkTransport.Value = null;
        }

        switch (mode)
        {
            case TransportMode.Steam:
                NetworkTransport.Value = new SteamTransport();
                ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), "Network transport set to Steam");
                break;
            case TransportMode.Lan:
                NetworkTransport.Value = new ReplantedTransport(true);
                ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), "Network transport set to LAN");
                break;
            case TransportMode.DirectIp:
                NetworkTransport.Value = new ReplantedTransport(false);
                ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), "Network transport set to Direct IP");
                break;
            default:
                NetworkTransport.Value = new OfflineTransport();
                ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), "Network transport set to Offline");
                break;
        }

        TransportMode = mode;
    }

    /// <summary>
    /// Initializes ReplantedLobby callbacks.
    /// </summary>
    internal static void Initialize()
    {
        InitializeSteam();
        InitializeLan();
        SetTransportMode(BloomEngineManager.BloomConfigs.TransportModeConfig.Value);
        NetworkManager.Heartbeat.OnClientHeartbeatTimeout += client =>
        {
            if (LobbyData.TryGet(out var lobbyData))
            {
                OnLobbyMemberLeave(lobbyData.ServerLobby, client.ClientId);
            }
        };

        ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), "Initialized");
    }

    /// <summary>
    /// Initializes all Steamworks callbacks for lobby and P2P networking events.
    /// </summary>
    internal static void InitializeSteam()
    {
        SteamMatchmaking.OnLobbyCreated += (Action<Result, Lobby>)((result, lobby) =>
        {
            OnLobbyCreatedCompleted(result, new ServerLobby(lobby));
        });

        SteamMatchmaking.OnLobbyEntered += (Action<Lobby>)(lobby =>
        {
            SteamTransport.LobbyOwnerCached = ID.Null;
            SteamTransport.SteamLobbyDataCached.Clear();
            SteamTransport.SteamLobbyMemberDataCached.Clear();
            OnLobbyEnteredCompleted(new ServerLobby(lobby));
        });

        SteamMatchmaking.OnLobbyDataChanged += (Action<Lobby>)((lobby) =>
        {
            SteamTransport.SteamLobbyDataCached.Clear();
            OnLobbyDataChanged(new ServerLobby(lobby));
        });

        SteamMatchmaking.OnLobbyMemberDataChanged += (Action<Lobby, Friend>)((lobby, friend) =>
        {
            SteamTransport.SteamLobbyMemberDataCached.Clear();
        });

        SteamMatchmaking.OnLobbyMemberJoined += (Action<Lobby, Friend>)((lobby, friend) =>
        {
            SteamTransport.LobbyOwnerCached = ID.Null;
            OnLobbyMemberJoined(new ServerLobby(lobby), friend.Id);
        });

        SteamMatchmaking.OnLobbyMemberLeave += (Action<Lobby, Friend>)((lobby, user) =>
        {
            SteamTransport.LobbyOwnerCached = ID.Null;
            OnLobbyMemberLeave(new ServerLobby(lobby), user.Id);
        });

        SteamNetworking.OnP2PSessionRequest += (Action<SteamId>)(steamId =>
        {
            OnP2PSessionRequest(steamId);
        });
    }

    /// <summary>
    /// Initializes all Lan callbacks for lobby and P2P networking events.
    /// </summary>
    internal static void InitializeLan()
    {
        ReplantedServer.OnLobbyCreatedCompleted += OnLobbyCreatedCompleted;

        ReplantedServer.OnLobbyEnteredCompleted += OnLobbyEnteredCompleted;

        ReplantedServer.OnLobbyDataChanged += OnLobbyDataChanged;

        ReplantedServer.OnLobbyMemberJoined += OnLobbyMemberJoined;

        ReplantedServer.OnLobbyMemberLeave += OnLobbyMemberLeave;
    }

    /// <summary>
    /// Creates a new lobby with a maximum of 2 players (Versus mode).
    /// </summary>
    internal static void CreateLobby()
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return;

        networkTransport.Matchmaking.CreateLobby(MAX_LOBBY_SIZE);
        Transitions.SetLoading();
    }

    /// <summary>
    /// Joins an existing lobby.
    /// </summary>
    internal static void JoinLobby(ILobbyMatchmaking.LobbyQuery lobbyQuery)
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return;

        ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), $"Joining lobby: {lobbyQuery.Value}");
        networkTransport.Matchmaking.JoinLobby(lobbyQuery);
        Transitions.SetLoading();
    }

    /// <summary>
    /// Resets the lobby state and transitions back to the Versus menu.
    /// </summary>
    internal static void ResetLobby(Action? callback = null)
    {
        if (!ReplantedClientData.LocalClient.TryGet(out var localClient))
            return;

        ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), "Restarting the lobby");
        localClient.Ready.Value = false;
        DiscordManager.OnLobbyRestart();
        InputManager.ResetPlayerInput();
        InputManager.SetListeningForNewDevice(true);
        if (LobbyData.TryGet(out var lobbyData))
        {
            lobbyData.UnsetAllTeams();
            lobbyData.LocalDespawnAll();
            lobbyData.InitializeData();
        }
        CoroutineManager.Instance.StopAllCoroutines();
        Transitions.SetLoading();
        Transitions.ToVersus(() =>
        {
            Transitions.ToGameplay(() =>
            {
                callback?.Invoke();
                localClient.Ready.Value = true;
            });
        });
        NetworkManager.Heartbeat.Start();
    }

    /// <summary>
    /// Leaves the current lobby and cleans up network connections.
    /// </summary>
    internal static void LeaveLobby(Action? callback = null)
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return;

        if (!LobbyData.TryGet(out var lobbyData))
        {
            ReplantedOnlineMod.Logger.Warning(typeof(ReplantedLobby), "Cannot leave - not in a lobby");
            return;
        }

        ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), $"Leaving lobby {lobbyData.LobbyId}");
        var lobbyId = lobbyData.LobbyId;
        lobbyData.Dispose();
        CoroutineManager.Instance.StopAllCoroutines();
        Transitions.SetLoading();
        Transitions.ToMainMenu(() =>
        {
            SteamClientPatch.TryClearTempApp();
            callback?.Invoke();
        });
        LobbyData.Value = null;
        networkTransport.Matchmaking.LeaveLobby(lobbyId);
        DiscordManager.OnLeftLobby();
        ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), "Successfully left lobby");
    }

    internal static void OnLobbyCreatedCompleted(Result result, ServerLobby lobby)
    {
        if (result == Result.OK)
        {
            ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), $"Lobby created successfully: {lobby.Id}");
        }
        else
        {
            Transitions.ToMainMenu();
            ReplantedOnlineMod.Logger.Error(typeof(ReplantedLobby), $"Lobby creation failed with result: {result}");
        }
    }

    internal static void OnLobbyEnteredCompleted(ServerLobby lobby)
    {
        LobbyData.Value?.Dispose();
        var lobbyData = LobbyData.Value = new(lobby, lobby.Id, lobby.OwnerId);
        lobbyData.InitializeData();

        int memberCount = GetLobbyMemberCount();
        for (int i = 0; i < memberCount; i++)
        {
            var member = GetLobbyMemberByIndex(i);
            lobbyData.OnClientJoined(member);

        }

        Transitions.ToVersus(() =>
        {
            NetworkManager.StartListening();
            lobbyData.UpdateLobbyStates();
            if (ReplantedClientData.LocalClient.TryGet(out var localClient))
            {
                localClient.Ready.Value = true;
            }
        });
        DiscordManager.OnJoinLobby();

        if (memberCount > 1)
        {
            ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), $"Joined lobby {lobbyData.LobbyId} with {memberCount} players");
        }
        else
        {
            ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), $"Joined lobby {lobbyData.LobbyId} with {memberCount} player");
        }
    }

    internal static void OnLobbyDataChanged(ServerLobby lobby)
    {
        if (!AmInLobby() || !LobbyData.TryGet(out var lobbyData))
            return;

        lobbyData.UpdateLobbyStates();
    }

    internal static void OnLobbyMemberJoined(ServerLobby lobby, ID clientId)
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return;

        if (!LobbyData.TryGet(out var lobbyData))
            return;

        if (lobby.Id != lobbyData.LobbyId)
        {
            ReplantedOnlineMod.Logger.Warning(typeof(ReplantedLobby), $"Member joined different lobby (ours: {lobbyData.LobbyId}, theirs: {lobby.Id})");
            return;
        }

        if (clientId.IsBanned())
        {
            return;
        }

        ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), $"Player {clientId} ({networkTransport.GetMemberName(clientId)}) joined the lobby");
        lobbyData.OnClientJoined(clientId);

        // If we're the host, request P2P session with the new player
        if (AmLobbyHost())
        {
            ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobby), $"Host initiating P2P connection with new player {clientId}");
            NetworkManager.Packet<NetworkObjectSpawnPacket>.Singleton.SendNetworkObjectsTo(clientId);
        }
    }

    internal static void OnLobbyMemberLeave(ServerLobby lobby, ID clientId)
    {
        if (!LobbyData.TryGet(out var lobbyData))
            return;

        if (AmLobbyHost())
        {
            ResetLobby(() =>
            {
                CustomPopupPanel.ShowLocalized("$POPUP_HEADER_LOBBY_RESTARTED", "$POPUP_OTHER_PLAYER_LEFT");
            });
        }
        else
        {
            if (lobby.OwnerId == clientId)
            {
                LeaveLobby(() =>
                {
                    CustomPopupPanel.ShowLocalized("$POPUP_HEADER_DISCONNECTED", "$POPUP_HOST_LEFT_GAME");
                });
            }
        }

        lobbyData.OnClientLeft(clientId);
    }

    internal static void OnP2PSessionRequest(ID clientId)
    {
        if (clientId.IsBanned())
            return;

        if (IsPlayerInOurLobby(clientId) && NetworkTransport.TryGet(out var networkTransport))
        {
            networkTransport.AcceptP2PSessionWithUser(clientId);
        }
    }

    /// <summary>
    /// Try to remove player from the lobby, if not the P2P will terminate ether way
    /// </summary>
    /// <param name="clientId">The CLient ID of the player to remove.</param>
    /// <param name="reason">The reason for the bam.</param>
    internal static void BanFromLobby(ID clientId, BanReason reason)
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return;

        if (!AmInLobby())
        {
            ReplantedOnlineMod.Logger.Warning(typeof(ReplantedLobby), "Cannot kick player - not in a lobby");
            return;
        }

        if (!AmLobbyHost())
        {
            ReplantedOnlineMod.Logger.Warning(typeof(ReplantedLobby), "Only the lobby host can kick players");
            return;
        }

        if (clientId == networkTransport.LocalClientId)
        {
            ReplantedOnlineMod.Logger.Warning(typeof(ReplantedLobby), "Cannot kick yourself");
            return;
        }

        if (!IsPlayerInOurLobby(clientId))
        {
            ReplantedOnlineMod.Logger.Warning(typeof(ReplantedLobby), $"Player {clientId} is not in the lobby");
            return;
        }

        NetworkManager.Packet<RemoveClientPacket>.Singleton.Send(clientId, reason);

        clientId.Ban();
    }

    /// <summary>
    /// Gets the number of clients currently in the lobby.
    /// </summary>
    /// <returns>The number of lobby clients.</returns>
    internal static int GetLobbyClientCount()
    {
        if (!LobbyData.TryGet(out var lobbyData))
            return -1;

        return lobbyData.AllClients.Count;
    }

    /// <summary>
    /// Gets the number of members currently in the lobby.
    /// </summary>
    /// <returns>The number of lobby members.</returns>
    internal static int GetLobbyMemberCount()
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return -1;

        if (!LobbyData.TryGet(out var lobbyData))
            return -1;

        return networkTransport.GetNumLobbyMembers(lobbyData.LobbyId);
    }

    /// <summary>
    /// Gets the Client ID of a lobby member by their index.
    /// </summary>
    /// <param name="index">The zero-based index of the lobby member.</param>
    /// <returns>The Client ID of the lobby member at the specified index.</returns>
    internal static ID GetLobbyMemberByIndex(int index)
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return ID.Null;

        if (!LobbyData.TryGet(out var lobbyData))
            return ID.Null;

        return networkTransport.GetLobbyMemberByIndex(lobbyData.LobbyId, index);
    }

    /// <summary>
    /// Gets the Client ID of the lobby owner.
    /// </summary>
    /// <returns>The CLient ID of the lobby owner.</returns>
    internal static ID GetLobbyOwner()
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return ID.Null;

        if (!LobbyData.TryGet(out var lobbyData))
            return ID.Null;

        return networkTransport.GetLobbyOwner(lobbyData.LobbyId);
    }

    /// <summary>
    /// Checks if a player is currently in our lobby.
    /// </summary>
    /// <param name="clientId">The Client ID of the player to check.</param>
    /// <returns>True if the player is in our lobby, false otherwise.</returns>
    internal static bool IsPlayerInOurLobby(ID clientId)
    {
        if (!LobbyData.TryGet(out var lobbyData))
            return false;

        foreach (var client in lobbyData.AllClients.Values)
        {
            if (client.ClientId == clientId)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Checks if the player is currently in a lobby.
    /// </summary>
    /// <returns>True if the player is in a lobby, false otherwise.</returns>
    internal static bool AmInLobby() => LobbyData.Value != null;

    /// <summary>
    /// Checks if the player is currently in a online lobby.
    /// </summary>
    /// <returns>True if the player is in a online lobby, false otherwise.</returns>
    internal static bool AmInOnlineLobby() => !IsOffline() && LobbyData.Value != null;

    /// <summary>
    /// Checks if the player is currently offline.
    /// </summary>
    /// <returns>True if the transport mode is <see cref="TransportMode.Offline"/>, false otherwise.</returns>
    internal static bool IsOffline() => TransportMode == TransportMode.Offline;

    /// <summary>
    /// Checks if the local player is the host of the current lobby.
    /// </summary>
    /// <returns>True if the local player is the lobby host, false otherwise.</returns>
    internal static bool AmLobbyHost()
    {
        return NetworkTransport.TryGet(out var networkTransport) && GetLobbyOwner() == networkTransport.LocalClientId;
    }

    /// <summary>
    /// Checks if a specific player is the host of the current lobby.
    /// </summary>
    /// <param name="id">The Client ID of the player to check.</param>
    /// <returns>True if the specified player is the lobby host, false otherwise.</returns>
    internal static bool AmLobbyHost(ID id)
    {
        return GetLobbyOwner() == id;
    }

    /// <summary>
    /// Gets the game code for the current lobby
    /// </summary>
    internal static string GetCurrentLobbyGameCode()
    {
        if (!NetworkTransport.TryGet(out var networkTransport))
            return string.Empty;

        if (!LobbyData.TryGet(out var lobbyData))
            return string.Empty;

        return networkTransport.GetLobbyData(lobbyData.LobbyId, ReplantedOnlineMod.Constants.Network.GAME_CODE_KEY);
    }
}