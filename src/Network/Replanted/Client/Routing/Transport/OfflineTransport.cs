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

    internal OfflineTransport()
    {
        Matchmaking = new OfflineLobbyMatchmaking(this);
    }

    public ILobbyMatchmaking Matchmaking { get; }

    public ID LocalClientId { get; } = new ID(0UL, IdType.ULong);

    internal ID LobbyId { get; set; } = ID.Null;

    internal int MaxPlayers { get; set; }

    public void Tick(float deltaTime) { }

    public bool IsP2PPacketAvailable(out uint msgSize, PacketChannel channel = PacketChannel.Main)
    {
        msgSize = 0;
        return false;
    }

    public bool SendP2PPacket(ID clientId, byte[] data, PacketChannel channel = PacketChannel.Main, P2PSend sendType = P2PSend.Reliable)
    {
        return true;
    }

    public bool ReadP2PPacket(PacketBuffer buffer, PacketChannel channel = PacketChannel.Main)
    {
        return false;
    }

    // ===== Lobby data =====
    public string GetLobbyData(ID lobbyId, string pchKey) => _lobbyData.GetValueOrDefault(pchKey, string.Empty);

    public bool SetLobbyData(ID lobbyId, string pchKey, string pchValue)
    {
        if (_lobbyData.TryGetValue(pchKey, out var old) && old == pchValue)
            return true;

        _lobbyData[pchKey] = pchValue;
        NotifyDataChanged();
        return true;
    }

    public bool DeleteLobbyData(ID lobbyId, string pchKey)
    {
        if (_lobbyData.Remove(pchKey))
            NotifyDataChanged();

        return true;
    }

    public bool RequestLobbyData(ID lobbyId) => true;

    // ===== Members: just you =====
    public string GetLobbyMemberData(ID lobbyId, ID clientId, string pchKey) =>
        clientId == LocalClientId ? _memberData.GetValueOrDefault(pchKey, string.Empty) : string.Empty;

    public void SetLobbyMemberData(ID lobbyId, string pchKey, string pchValue) => _memberData[pchKey] = pchValue;

    public int GetNumLobbyMembers(ID lobbyId) => LobbyId == ID.Null ? 0 : 1;

    public ID GetLobbyMemberByIndex(ID lobbyId, int memberIndex) => memberIndex == 0 ? LocalClientId : ID.Null;

    public string GetMemberName(ID clientId) => "Offline Player";

    public ID GetLobbyOwner(ID lobbyId) => LocalClientId;

    // ===== Sessions and settings =====
    public bool AcceptP2PSessionWithUser(ID clientId) => true;

    public bool CloseP2PSessionWithUser(ID clientId) => true;

    public bool SetLobbyMemberLimit(ID lobbyId, int maxMembers)
    {
        MaxPlayers = maxMembers;
        return true;
    }

    public bool SetLobbyJoinable(ID lobbyId, bool lobbyJoinable) => true;

    public bool SetLobbyType(ID lobbyId, LobbyType lobbyType) => true;

    internal ServerLobby CreateServerLobby() => new(
        lobbyId: LobbyId,
        ownerId: LocalClientId,
        isJoinable: false,
        maxPlayers: MaxPlayers,
        mods: ReplantedOnlineApi.ModList,
        gameCode: "OFFLINE",
        name: "Offline Lobby");

    internal void Reset()
    {
        LobbyId = ID.Null;
        _lobbyData.Clear();
        _memberData.Clear();
    }

    private void NotifyDataChanged()
    {
        MainThreadDispatcher.Execute(() =>
        {
            if (LobbyId != ID.Null)
                ReplantedLobby.OnLobbyDataChanged(CreateServerLobby());
        });
    }

    public void Dispose() => Reset();
}