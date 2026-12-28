using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.SyncLobby)]
internal sealed class SyncLobbyPacket : IPacketMessage<ID>
{
    /// <inheritdoc/>
    public void Send(ID targetId)
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        if (!lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
            return;

        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.SyncLobby);
        versusModeConfig.Serialize(packetWriter);
        NetworkManager.EndPacketAndSendTo(targetId, packetWriter, PacketChannel.Main, true);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        if (!sender.AmHost)
            return;

        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        if (!lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
            return;

        if (!ReplantedClientData.LocalClient.TryGet(out var localClient))
            return;

        versusModeConfig.Deserialize(packetReader);
        localClient.ReceivedConfig.Value = true;
    }
}
