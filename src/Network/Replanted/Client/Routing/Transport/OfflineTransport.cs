using Il2CppSteamworks;
using ReplantedOnline.Api;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.MonoScripts.Unity;
using ReplantedOnline.Network.Replanted.Client.Routing.Matchmaking;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Transport;

/// <summary>
/// A fake transport with a single local player. Nothing leaves the machine.
/// </summary>
internal sealed class OfflineTransport : INetworkTransport
{
    private readonly Dictionary<string, string> _lobbyData = [];
    private readonly Dictionary<string, string> _memberData = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="OfflineTransport"/> class.
    /// </summary>
    internal OfflineTransport()
    {
        Matchmaking = new OfflineLobbyMatchmaking(this);
    }

    /// <inheritdoc/>
    public ILobbyMatchmaking Matchmaking { get; }

    /// <summary>
    /// Gets the identifier of the local offline client.
    /// </summary>
    public ID LocalClientId { get; } = new ID(0UL, IdType.ULong);

    /// <summary>
    /// Gets or sets the identifier of the current offline lobby, or <see cref="ID.Null"/> if none.
    /// </summary>
    internal ID LobbyId { get; set; } = ID.Null;

    /// <summary>
    /// Gets or sets the maximum number of players allowed in the offline lobby.
    /// </summary>
    internal int MaxPlayers { get; set; }

    /// <inheritdoc/>
    public void Tick(float deltaTime) { }

    /// <inheritdoc/>
    public bool IsP2PPacketAvailable(out uint msgSize, PacketChannel channel = PacketChannel.Main)
    {
        msgSize = 0;
        return false;
    }

    /// <inheritdoc/>
    public bool SendP2PPacket(ID clientId, byte[] data, PacketChannel channel = PacketChannel.Main, P2PSend sendType = P2PSend.Reliable)
    {
        return true;
    }

    /// <inheritdoc/>
    public bool ReadP2PPacket(PacketBuffer buffer, PacketChannel channel = PacketChannel.Main)
    {
        return false;
    }

    // ===== Lobby data =====

    /// <inheritdoc/>
    public string GetLobbyData(ID lobbyId, string pchKey) => _lobbyData.GetValueOrDefault(pchKey, string.Empty);

    /// <inheritdoc/>
    public bool SetLobbyData(ID lobbyId, string pchKey, string pchValue)
    {
        if (_lobbyData.TryGetValue(pchKey, out var old) && old == pchValue)
            return true;

        _lobbyData[pchKey] = pchValue;
        NotifyDataChanged();
        return true;
    }

    /// <inheritdoc/>
    public bool DeleteLobbyData(ID lobbyId, string pchKey)
    {
        if (_lobbyData.Remove(pchKey))
            NotifyDataChanged();

        return true;
    }

    /// <inheritdoc/>
    public bool RequestLobbyData(ID lobbyId) => true;

    // ===== Members: just you =====

    /// <inheritdoc/>
    public string GetLobbyMemberData(ID lobbyId, ID clientId, string pchKey) =>
        clientId == LocalClientId ? _memberData.GetValueOrDefault(pchKey, string.Empty) : string.Empty;

    /// <inheritdoc/>
    public void SetLobbyMemberData(ID lobbyId, string pchKey, string pchValue) => _memberData[pchKey] = pchValue;

    /// <inheritdoc/>
    public int GetNumLobbyMembers(ID lobbyId) => LobbyId == ID.Null ? 0 : 1;

    /// <inheritdoc/>
    public ID GetLobbyMemberByIndex(ID lobbyId, int memberIndex) => memberIndex == 0 ? LocalClientId : ID.Null;

    /// <inheritdoc/>
    public string GetMemberName(ID clientId) => "Offline Player";

    /// <inheritdoc/>
    public ID GetLobbyOwner(ID lobbyId) => LocalClientId;

    // ===== Sessions and settings =====

    /// <inheritdoc/>
    public bool AcceptP2PSessionWithUser(ID clientId) => true;

    /// <inheritdoc/>
    public bool CloseP2PSessionWithUser(ID clientId) => true;

    /// <inheritdoc/>
    public bool SetLobbyMemberLimit(ID lobbyId, int maxMembers)
    {
        MaxPlayers = maxMembers;
        return true;
    }

    /// <inheritdoc/>
    public bool SetLobbyJoinable(ID lobbyId, bool lobbyJoinable) => true;

    /// <inheritdoc/>
    public bool SetLobbyType(ID lobbyId, LobbyType lobbyType) => true;

    /// <summary>
    /// Creates a <see cref="ServerLobby"/> snapshot representing the current offline lobby.
    /// </summary>
    /// <returns>A server lobby descriptor populated from the current offline state.</returns>
    internal ServerLobby CreateServerLobby() => new(
        lobbyId: LobbyId,
        ownerId: LocalClientId,
        isJoinable: false,
        maxPlayers: MaxPlayers,
        mods: ReplantedOnlineApi.ModList,
        gameCode: "OFFLINE",
        name: "Offline Lobby");

    /// <summary>
    /// Resets the offline transport to its initial state, clearing the lobby ID and all lobby/member data.
    /// </summary>
    internal void Reset()
    {
        LobbyId = ID.Null;
        _lobbyData.Clear();
        _memberData.Clear();
    }

    /// <summary>
    /// Notifies listeners that lobby data changed, dispatching the callback on the main thread
    /// when a lobby is currently active.
    /// </summary>
    private void NotifyDataChanged()
    {
        MainThreadDispatcher.Execute(() =>
        {
            if (LobbyId != ID.Null)
                ReplantedLobby.OnLobbyDataChanged(CreateServerLobby());
        });
    }

    /// <inheritdoc/>
    public void Dispose() => Reset();
}