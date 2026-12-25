using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Network.Replanted.Serialization;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.SyncDancerFrame, false)]
internal sealed class SyncDancerFramePacket : IPacketMessage<bool>
{
    /// <inheritdoc/>
    public void Send(bool isDancing)
    {
        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.SyncDancerFrame);
        packetWriter.WriteBool(isDancing);
        NetworkManager.EndPacketAndSend(packetWriter, PacketChannel.Buffered, false, false);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        if (!sender.AmHost)
            return;

        VersusGameplayManager.IsDancingThisFrameSynced = packetReader.ReadBool();
    }
}
