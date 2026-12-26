using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Modules.Replanted;
using ReplantedOnline.Modules.Replanted.Panel;
using ReplantedOnline.MonoScripts.Unity;
using ReplantedOnline.Network.Replanted.Client.Routing.Transport;
using ReplantedOnline.Network.Replanted.Server;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Utilities.MelonLoader;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Matchmaking;

/// <summary>
/// IP based implementation of <see cref="ILobbyMatchmaking"/> for LAN and direct connections.
/// </summary>
internal sealed class ReplantedLobbyMatchmaking(ReplantedTransport replantedTransport) : ILobbyMatchmaking
{
    /// <summary>
    /// Query key that joins the first lobby found on the LAN. The value is ignored.
    /// </summary>
    internal const string FIRST_LAN_KEY = "first_lan";

    /// <summary>
    /// Query key that joins directly. The value is "host:port".
    /// </summary>
    internal const string ADDRESS_KEY = "address";

    private bool _isJoining;
    private bool _hasJoined;

    /// <inheritdoc/>
    public INetworkTransport NetworkTransport { get; } = replantedTransport;

    /// <inheritdoc/>
    public void CreateLobby(int maxPlayers)
    {
        ReplantedServer.StartHost(maxPlayers, replantedTransport.BroadcastOnLan);
    }

    /// <inheritdoc/>
    public void JoinLobby(ILobbyMatchmaking.LobbyQuery query)
    {
        switch (query.Key)
        {
            case FIRST_LAN_KEY:
                _ = JoinFirstLanLobby();
                break;
            case ADDRESS_KEY:
                int split = query.Value.LastIndexOf(':');
                if (split > 0 && int.TryParse(query.Value[(split + 1)..], out int port))
                {
                    _ = JoinDirectAsync(query.Value[..split].Trim('[', ']'), port);
                }
                else
                {
                    ReplantedOnlineMod.Logger.Error(typeof(ReplantedLobbyMatchmaking), $"Invalid address: {query.Value}");
                }
                break;
            default:
                ReplantedOnlineMod.Logger.Warning(typeof(ReplantedLobbyMatchmaking), $"Unsupported lobby query key: {query.Key}");
                break;
        }
    }

    /// <summary>
    /// Joins a lobby already discovered on the LAN.
    /// </summary>
    /// <param name="lobbyId">The identifier of the discovered lobby to join.</param>
    private static void JoinLobbyFromBroadcast(ID lobbyId)
    {
        var broadcast = ReplantedServer.Server.ServerBroadcast;
        if (broadcast == null)
        {
            ReplantedOnlineMod.Logger.Error(typeof(ReplantedLobbyMatchmaking), "Cannot join by lobby ID: LAN broadcast is disabled.");
            return;
        }

        var serverData = broadcast.GetDiscoveredServer(lobbyId);
        if (serverData != null)
        {
            ReplantedServer.StartClient(ConnectionMode.LanClient);
            _ = ReplantedServer.Server.JoinServer(serverData);
        }
    }

    /// <inheritdoc/>
    public void LeaveLobby(ID lobbyId)
    {
        _hasJoined = false;
        _isJoining = false;
        ReplantedServer.Leave();
    }

    /// <inheritdoc/>
    public string GenerateGameCode(ID lobbyId) => string.Empty;

    /// <summary>
    /// Searches the LAN for the first available lobby and joins it, showing a disconnect popup on failure.
    /// </summary>
    private async Task JoinFirstLanLobby()
    {
        if (_isJoining || _hasJoined)
            return;

        Transitions.SetLoading();
        try
        {
            _isJoining = true;
            ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobbyMatchmaking), "Searching for lobbies...");

            var broadcast = ReplantedServer.Server.ServerBroadcast;
            if (broadcast == null)
            {
                ReplantedOnlineMod.Logger.Error(typeof(ReplantedLobbyMatchmaking), "LAN broadcast is disabled on this transport instance.");
                _isJoining = false;
                ShowDisconnectPopup("$POPUP_NO_LAN_LOBBIES_FOUND");
                return;
            }

            var serverData = await broadcast.DiscoverFirstLobby();
            if (serverData == null)
            {
                ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobbyMatchmaking), "No lobbies found");
                _isJoining = false;
                ShowDisconnectPopup("$POPUP_NO_LAN_LOBBIES_FOUND");
                return;
            }

            ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobbyMatchmaking), $"Found lobby: {serverData.GetServerName()}");
            JoinLobbyFromBroadcast(serverData.LobbyId);
            _hasJoined = true;
            _isJoining = false;
        }
        catch (Exception ex)
        {
            ReplantedOnlineMod.Logger.Error(typeof(ReplantedLobbyMatchmaking), $"Error: {ex.Message}");
            ReplantedServer.AbortClient();
            _isJoining = false;
            ShowDisconnectPopup("$POPUP_ERROR_JOINING_LAN_LOBBY");
        }
    }

    /// <summary>
    /// Connects directly to a host at the specified address and port, showing a disconnect popup on failure.
    /// </summary>
    /// <param name="host">The host address to connect to.</param>
    /// <param name="port">The port to connect to.</param>
    private async Task JoinDirectAsync(string host, int port)
    {
        if (_isJoining || _hasJoined)
            return;

        Transitions.SetLoading();
        try
        {
            _isJoining = true;
            ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobbyMatchmaking), $"Connecting to {host}:{port}...");

            ReplantedServer.StartClient(ConnectionMode.DirectClient);
            if (!await ReplantedServer.Server.JoinServerDirect(host, port))
            {
                ReplantedOnlineMod.Logger.Msg(typeof(ReplantedLobbyMatchmaking), $"Failed to join {host}:{port}");
                ReplantedServer.AbortClient();
                _isJoining = false;
                ShowDisconnectPopup("$POPUP_ERROR_JOINING_IP_LOBBY");
                return;
            }

            _hasJoined = true;
            _isJoining = false;
        }
        catch (Exception ex)
        {
            ReplantedOnlineMod.Logger.Error(typeof(ReplantedLobbyMatchmaking), $"Error: {ex.Message}");
            ReplantedServer.AbortClient();
            _isJoining = false;
            ShowDisconnectPopup("$POPUP_ERROR_JOINING_IP_LOBBY");
        }
    }

    /// <summary>
    /// Displays a localized disconnect popup on the main thread and returns to the main menu.
    /// </summary>
    /// <param name="localizationKey">The localization key for the popup body text.</param>
    private static void ShowDisconnectPopup(string localizationKey)
    {
        MainThreadDispatcher.Execute(() =>
        {
            Transitions.ToMainMenu(() =>
            {
                CustomPopupPanel.ShowLocalized("$POPUP_HEADER_DISCONNECTED", localizationKey);
            });
        });
    }
}