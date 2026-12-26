using Il2CppSteamworks;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Client.Routing.Matchmaking;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Network.Replanted.Server;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Transport;

/// <summary>
/// Provides IP-based network transport functionality.
/// Supports LAN discovery, direct IP/hostname connections, and dedicated hosting.
/// </summary>
internal sealed class ReplantedTransport : INetworkTransport
{
    internal ReplantedTransport(bool enableBroadcast)
    {
        BroadcastOnLan = enableBroadcast;
        ReplantedServer.Server = new ReplantedServer(enableBroadcast);
        Matchmaking = new ReplantedLobbyMatchmaking(this);
    }

    /// <summary>
    /// Whether this transport should advertise hosted lobbies on the LAN.
    /// </summary>
    internal bool BroadcastOnLan { get; }

    public ILobbyMatchmaking Matchmaking { get; }

    public ID LocalClientId => ReplantedServer.Server.LocalMemberId;

    public void Tick(float deltaTime) { }

    // ===== P2P Packet Methods =====
    public bool IsP2PPacketAvailable(out uint msgSize, PacketChannel channel = PacketChannel.Main)
    {
        msgSize = 0;
        return ReplantedServer.Server.IsP2PPacketAvailable(ref msgSize, channel);
    }

    public bool SendP2PPacket(ID clientId, byte[] data, PacketChannel channel = PacketChannel.Main, P2PSend sendType = P2PSend.Reliable)
    {
        return ReplantedServer.Server.SendP2PPacket(clientId, data, channel);
    }

    public bool ReadP2PPacket(PacketBuffer buffer, PacketChannel channel = PacketChannel.Main)
    {
        return ReplantedServer.Server.ReadP2PPacket(buffer, channel);
    }

    // ===== Lobby Data Methods =====
    public string GetLobbyData(ID lobbyId, string pchKey)
    {
        if (ReplantedServer.Server.ServerData?.Data.TryGetValue(pchKey, out var value) == true)
        {
            return value;
        }
        return string.Empty;
    }

    public bool SetLobbyData(ID lobbyId, string pchKey, string pchValue)
    {
        if (!ReplantedServer.Server.IsHost) return false;
        ReplantedServer.Server.SetLobbyData(pchKey, pchValue);
        return true;
    }

    public bool DeleteLobbyData(ID lobbyId, string pchKey)
    {
        if (!ReplantedServer.Server.IsHost) return false;
        ReplantedServer.Server.SetLobbyData(pchKey, string.Empty, true);
        return true;
    }

    public bool RequestLobbyData(ID lobbyId) => true;

    // ===== Lobby Member Data Methods =====
    public string GetLobbyMemberData(ID lobbyId, ID clientId, string pchKey)
    {
        if (ReplantedServer.Server.Members.TryGetValue(clientId, out var client))
        {
            return client.Data.TryGetValue(pchKey, out var value) ? value : string.Empty;
        }
        return string.Empty;
    }

    public void SetLobbyMemberData(ID lobbyId, string pchKey, string pchValue)
    {
        ReplantedServer.Server.SetMemberData(pchKey, pchValue);
    }

    // ===== Lobby Member Management Methods =====
    public int GetNumLobbyMembers(ID lobbyId) => ReplantedServer.Server.Members.Count;

    public ID GetLobbyMemberByIndex(ID lobbyId, int memberIndex)
    {
        var clients = ReplantedServer.Server.Members.Values.ToList();
        return memberIndex >= 0 && memberIndex < clients.Count
            ? clients[memberIndex].MemberId
            : ID.Null;
    }

    public string GetMemberName(ID clientId)
    {
        if (ReplantedServer.Server.Members.TryGetValue(clientId, out var client))
        {
            return client.PlayerName;
        }
        return "???";
    }

    public bool SetLobbyMemberLimit(ID lobbyId, int maxMembers)
    {
        if (!ReplantedServer.Server.IsHost) return false;
        ReplantedServer.Server.ServerData?.SetMaxPlayerCount(maxMembers);
        return true;
    }

    // ===== P2P Session Management Methods =====
    public bool AcceptP2PSessionWithUser(ID clientId)
    {
        if (ReplantedServer.Server.PendingRequests.Contains(clientId))
        {
            ReplantedServer.Server.PendingRequests.Remove(clientId);
            return true;
        }
        return false;
    }

    public bool CloseP2PSessionWithUser(ID clientId)
    {
        if (ReplantedServer.Server.Members.TryGetValue(clientId, out var client))
        {
            ReplantedServer.Server.RemoveMember(client);
            return true;
        }
        return false;
    }

    // ===== Lobby Settings Methods =====
    public bool SetLobbyJoinable(ID lobbyId, bool lobbyJoinable)
    {
        if (!ReplantedServer.Server.IsHost) return false;
        ReplantedServer.Server.ServerData?.SetIsJoinable(lobbyJoinable);
        return true;
    }

    public bool SetLobbyType(ID lobbyId, LobbyType lobbyType) => true;

    public ID GetLobbyOwner(ID lobbyId) => ReplantedServer.Server.ServerData.HostId;

    public void Dispose()
    {
        Matchmaking.LeaveLobby(ID.Null);
        ReplantedServer.Server.Dispose();
    }
}