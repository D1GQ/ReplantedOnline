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
        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.SyncLobby);
        ReplantedLobby.LobbyData!.VersusModeConfig.Serialize(packetWriter);
        NetworkManager.EndPacketAndSendTo(targetId, packetWriter, PacketChannel.Main, true);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        if (!sender.AmHost)
            return;

        ReplantedLobby.LobbyData!.VersusModeConfig.Deserialize(packetReader);
        ReplantedClientData.LocalClient?.ReceivedConfig.Value = true;
    }
}
