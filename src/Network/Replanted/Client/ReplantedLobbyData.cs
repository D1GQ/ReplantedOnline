using Il2CppSteamworks;
using ReplantedOnline.Api;
using ReplantedOnline.Data;
using ReplantedOnline.Data.Json.Config.Replanted;
using ReplantedOnline.Data.Network;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Interfaces.Versus;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded;
using ReplantedOnline.Modules.Replanted.Panel;
using ReplantedOnline.Network.Replanted.Client.Object;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Network.Replanted.Client.Routing.Packet;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Client;

/// <summary>
/// Represents the network data and state for a ReplantedOnline lobby.
/// Manages client information, lobby membership, and game state synchronization.
/// </summary>
internal sealed class ReplantedLobbyData : IDisposable
{
    /// <summary>
    /// Initializes a new instance of the ReplantedLobbyData class with specified IDs.
    /// </summary>
    /// <param name="serverLobby">The Lobby transport instance.</param>
    /// <param name="lobbyId">The Lobby ID of the lobby.</param>
    /// <param name="hostId">The Client ID of the lobby host.</param>
    internal ReplantedLobbyData(ServerLobby serverLobby, ID lobbyId, ID hostId)
    {
        ServerLobby = serverLobby;
        LobbyId = lobbyId;
        HostId = hostId;
    }

    /// <summary>
    /// Gets the lobby transport instance .
    /// </summary>
    internal readonly ServerLobby ServerLobby;

    /// <summary>
    /// Gets the Code of this lobby.
    /// </summary>
    internal string LobbyCode = string.Empty;

    /// <summary>
    /// Gets the Steam ID of this lobby.
    /// </summary>
    internal readonly ID LobbyId = ID.Null;

    /// <summary>
    /// Gets or Sets the Steam ID of the host.
    /// </summary>
    internal readonly ID HostId = ID.Null;

    /// <summary>
    /// Lock object used for thread synchronization when accessing or modifying the AllClients dictionary.
    /// </summary>
    private readonly object _lock = new();

    /// <summary>
    /// Gets or sets the dictionary of all connected clients in the lobby, keyed by their Steam ID.
    /// </summary>
    internal Dictionary<ID, ReplantedClientData> AllClients = [];

    /// <summary>
    /// Gets or sets the current versus mode config.
    /// </summary>
    internal readonly NullableVar<VersusModeConfig> VersusModeConfig = new();

    /// <summary>
    /// Gets or sets the current Arena.
    /// </summary>
    internal readonly NullableVar<IArena> CurrentArena = new();

    /// <summary>
    /// Gets or sets the current Gamemode.
    /// </summary>
    internal readonly NullableVar<IVersusGamemode> CurrentGamemode = new();

    /// <summary>
    /// Gets or sets the dictionary of all network objects spawned.
    /// </summary>
    internal readonly Dictionary<NetworkIdentifier, NetworkObject> NetworkObjectsSpawned = [];

    /// <summary>
    /// Gets or sets the list of all dirty network objects.
    /// </summary>
    internal readonly List<NetworkObject> DirtyNetworkObjects = [];

    /// <summary>
    /// Network class Id pool.
    /// </summary>
    internal NetworkIdentifierPool NetworkIdPool = new();

    /// <summary>
    /// Handles the event when a client joins the lobby.
    /// </summary>
    /// <param name="clientId">The unique identifier of the client that joined.</param>
    internal void OnClientJoined(ID clientId)
    {
        if (!ReplantedLobby.NetworkTransport.TryGet(out var networkTransport))
            return;

        networkTransport.Matchmaking.UpdateLobbyJoinable(false);
        networkTransport.SetLobbyMemberLimit(LobbyId, ReplantedLobby.MAX_LOBBY_SIZE);

        lock (_lock)
        {
            AllClients[clientId] = new(clientId);
        }

        SortClients();

        VersusLobbyManager.UpdateSideVisuals();

        if (ReplantedLobby.AmLobbyHost())
        {
            networkTransport.Matchmaking.UpdateLobbyJoinable();

            if (ReplantedClientData.LocalClient.TryGet(out var localClient) && localClient.ClientId != clientId)
            {
                NetworkManager.Packet<SyncLobbyPacket>.Singleton.Send(clientId);
            }
        }
    }

    /// <summary>
    /// Handles the event when a client leaves the lobby.
    /// </summary>
    /// <param name="clientId">The unique identifier of the client that left.</param>
    internal void OnClientLeft(ID clientId)
    {
        if (!ReplantedLobby.NetworkTransport.TryGet(out var networkTransport))
            return;

        networkTransport.Matchmaking.UpdateLobbyJoinable(false);
        networkTransport.SetLobbyMemberLimit(LobbyId, ReplantedLobby.MAX_LOBBY_SIZE);

        lock (_lock)
        {
            AllClients.Remove(clientId);
        }
        networkTransport.CloseP2PSessionWithUser(clientId);

        SortClients();

        VersusLobbyManager.UpdateSideVisuals();

        if (ReplantedLobby.AmLobbyHost())
        {
            networkTransport.Matchmaking.UpdateLobbyJoinable();
        }
    }

    /// <summary>
    /// Sorts the client list to match the order of members in the lobby.
    /// </summary>
    private void SortClients()
    {
        int memberCount = ReplantedLobby.GetLobbyMemberCount();
        var members = new List<ID>();

        for (int i = 0; i < memberCount; i++)
        {
            var member = ReplantedLobby.GetLobbyMemberByIndex(i);
            members.Add(member);
        }

        var newClients = new Dictionary<ID, ReplantedClientData>();
        foreach (var id in members)
        {
            if (AllClients.TryGetValue(id, out var clientData))
            {
                newClients[id] = clientData;
            }
        }

        lock (_lock)
        {
            AllClients = newClients;
        }
    }

    /// <summary>
    /// Determines whether all connected clients are currently marked as ready.
    /// </summary>
    /// <returns>true if every client is ready; otherwise, false.</returns>
    internal bool AllClientsReady() => AllClients.Values.All(c => c.Ready.Value && c.ReceivedConfig.Value);

    /// <summary>
    /// Sets all clients team to None.
    /// </summary>
    internal void UnsetAllTeams()
    {
        foreach (var client in AllClients.Values)
        {
            client.Team = PlayerTeam.None;
        }
    }

    /// <summary>
    /// Handles the spawning of a network object by adding it to the collection of spawned objects
    /// </summary>
    /// <param name="networkObj">The network object to spawn.</param>
    internal void OnNetworkObjectSpawn(NetworkObject networkObj)
    {
        NetworkObjectsSpawned[networkObj.NetworkId] = networkObj;
        networkObj.IsOnNetwork = true;
    }

    /// <summary>
    /// Handles the despawning of a network object by removing it from the collection of spawned objects,
    /// </summary>
    /// <param name="networkObj">The network object to despawn.</param>
    internal void OnNetworkObjectDespawn(NetworkObject networkObj)
    {
        foreach (var netChild in networkObj.ChildNetworkObjects)
        {
            OnNetworkObjectDespawn(netChild);
        }

        NetworkObjectsSpawned.Remove(networkObj.NetworkId);
        DirtyNetworkObjects.Remove(networkObj);
        networkObj.IsOnNetwork = false;
        networkObj.OnDespawn();
        networkObj.OwnerId = ID.Null;

        if (!networkObj.AmChild)
        {
            NetworkIdPool.Free(networkObj.NetworkId);
        }

        networkObj.NetworkId = NetworkIdentifier.Null;
    }

    /// <summary>
    /// Locally despawns all network objects and clears the spawned objects dictionary
    /// </summary>
    internal void LocalDespawnAll()
    {
        foreach (var kvp in NetworkObjectsSpawned.ToArray())
        {
            var networkObject = kvp.Value;
            if (networkObject == null)
            {
                NetworkObjectsSpawned.Remove(kvp.Key);
                continue;
            }

            var child = networkObject.AmChild;
            if (!child && networkObject.gameObject != null)
            {
                UnityEngine.Object.Destroy(networkObject.gameObject);
            }

            NetworkObjectsSpawned.Remove(kvp.Key);
            if (!child)
            {
                NetworkIdPool.Free(kvp.Key);
            }
        }
    }

    /// <summary>
    /// Indicates whether the lobby is joinable.
    /// </summary>
    internal LobbyVar<bool> LobbyJoinable { get; } = new(nameof(LobbyJoinable), true);

    /// <summary>
    /// Indicates whether the lobby is currently in the process of restarting.
    /// </summary>
    internal LobbyVar<bool> LobbyRestarting { get; } = new(nameof(LobbyRestarting), false);

    /// <summary>
    /// Indicates whether the host is currently selecting their sides/teams.
    /// </summary>
    internal LobbyVar<bool> PickingSides { get; } = new(nameof(PickingSides), true);

    /// <summary>
    /// Indicates whether the game has started.
    /// </summary>
    internal LobbyVar<bool> HasStarted { get; } = new(nameof(HasStarted), false);

    /// <summary>
    /// Gets or sets the team assigned to the host client.
    /// </summary>
    internal LobbyVar<PlayerTeam> HostTeam { get; } = new(nameof(HostTeam), PlayerTeam.None);

    /// <summary>
    /// Gets or sets the currently selected arena for the game.
    /// </summary>
    internal LobbyVar<ArenaType> ArenaType { get; } = new(nameof(ArenaType), Enums.Versus.ArenaType.Day);

    /// <summary>
    /// Gets or sets the currently selected Gamemode for the game.
    /// </summary>
    internal VersusGamemodeType GamemodeType { get; set; } = default;

    /// <summary>
    /// Indicates whether the client is ready to process network objects.
    /// </summary>
    internal bool ReadyForNetworkObjects { get; set; } = false;

    private bool _firstInitialize;

    /// <summary>
    /// Initializes lobby data to default.
    /// </summary>
    internal void InitializeData()
    {
        if (!ReplantedLobby.NetworkTransport.TryGet(out var networkTransport))
            return;

        VersusModeConfig.Value ??= DataManager.VersusModeConfig;

        if (!_firstInitialize)
        {
            _firstInitialize = true;

            if (ReplantedLobby.AmLobbyHost())
            {
                networkTransport.SetLobbyData(LobbyId, ReplantedOnlineMod.Constants.Network.MOD_KEY, ReplantedOnlineMod.ModInfo.MOD_GUID);
                networkTransport.SetLobbyData(LobbyId, ReplantedOnlineMod.Constants.Network.MOD_MODS_KEY, ReplantedOnlineApi.ModList.Serialize());
                LobbyCode = networkTransport.Matchmaking.GenerateGameCode(LobbyId);
                networkTransport.SetLobbyData(LobbyId, ReplantedOnlineMod.Constants.Network.GAME_CODE_KEY, LobbyCode);
                networkTransport.SetLobbyType(LobbyId, LobbyType.Public);
            }
            else
            {
                LobbyCode = networkTransport.GetLobbyData(LobbyId, ReplantedOnlineMod.Constants.Network.GAME_CODE_KEY);
            }
        }

        NetworkIdPool?.Dispose();
        NetworkIdPool = new();
        CurrentArena.Value = null;
        CurrentGamemode.Value = null;
        LobbyJoinable.Value = true;
        LobbyRestarting.Value = false;
        PickingSides.Value = true;
        HasStarted.Value = false;
        HostTeam.Value = PlayerTeam.None;
        ArenaType.Value = Enums.Versus.ArenaType.Day;
        GamemodeType = default;
        ReadyForNetworkObjects = false;

        if (ReplantedLobby.AmLobbyHost())
        {
            networkTransport.Matchmaking.UpdateLobbyJoinable();
        }
    }


    /// <summary>
    /// Initiates a lobby reset sequence.
    /// Only the host can trigger a lobby reset.
    /// </summary>
    internal void ResetLobby()
    {
        if (ReplantedLobby.AmLobbyHost())
        {
            LobbyRestarting.Value = true;
            NetworkManager.Packet<ResetLobbyPacket>.Singleton.Send();
            ReplantedLobby.ResetLobby();
        }
    }

    /// <summary>
    /// Updates the lobby states base on lobby data.
    /// </summary>
    internal void UpdateLobbyStates()
    {
        if (HasStarted.Value || LobbyRestarting.Value)
            return;

        var hostTeam = HostTeam.Value;
        if (hostTeam is PlayerTeam.None)
        {
            InputManager.ResetPlayerInput();
            UnsetAllTeams();
            VersusLobbyManager.UpdateSideVisuals();
        }
        else if (ReplantedLobby.LobbyData.TryGet(out var lobbyData) && ReplantedClientData.LocalClient.TryGet(out var localClient))
        {
            var otherTeam = hostTeam.GetOppositeTeam();
            if (ReplantedLobby.AmLobbyHost())
            {
                localClient.Team = hostTeam;
                foreach (var client in lobbyData.AllClients.Values)
                {
                    if (client.AmLocal)
                        continue;

                    client?.Team = otherTeam;
                }
                InputManager.SetPlayerInput(hostTeam);
            }
            else
            {
                localClient.Team = otherTeam;

                foreach (var client in lobbyData.AllClients.Values)
                {
                    if (!client.AmHost)
                        continue;

                    client?.Team = hostTeam;
                    break;
                }

                InputManager.SetPlayerInput(otherTeam);
            }

            VersusLobbyManager.UpdateSideVisuals();
        }

        ArenaSelectorPanel.SetPreview(ArenaType.Value);
    }

    /// <summary>
    /// Dispose of the lobby data.
    /// </summary>
    public void Dispose()
    {
        LocalDespawnAll();
        AllClients?.Clear();
        NetworkObjectsSpawned?.Clear();
        LobbyCode = string.Empty;
        NetworkIdPool?.Dispose();
    }
}