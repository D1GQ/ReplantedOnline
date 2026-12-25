using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Serialization;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.HeartbeatRequest, false)]
internal sealed class HeartbeatRequestPacket : IPacketMessage<uint>
{
    /// <inheritdoc/>
    public void Send(uint timeStamp)
    {
        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.HeartbeatRequest);
        packetWriter.WriteUInt(timeStamp);
        NetworkManager.EndPacketAndSend(packetWriter, PacketChannel.Buffered, false, false);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        uint timeStamp = packetReader.ReadUInt();
        NetworkManager.Packet<HeartbeatPacket>.Singleton.Send(sender.ClientId, timeStamp);
    }
}
