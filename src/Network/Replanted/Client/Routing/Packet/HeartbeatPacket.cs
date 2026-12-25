using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.Heartbeat, false)]
internal sealed class HeartbeatPacket : IPacketMessage<ID, uint>
{
    /// <inheritdoc/>
    public void Send(ID targetId, uint timeStamp)
    {
        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.Heartbeat);
        packetWriter.WriteUInt(timeStamp);
        NetworkManager.EndPacketAndSendTo(targetId, packetWriter, PacketChannel.Buffered, false);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        uint timeStamp = packetReader.ReadUInt();
        NetworkManager.NetworkHeartbeat.HandleHeartbeat(sender, timeStamp);
    }
}
