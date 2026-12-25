using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Serialization;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.ResetLobby)]
internal sealed class ResetLobbyPacket : IPacketMessage
{
    /// <inheritdoc/>
    public void Send()
    {
        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.ResetLobby);
        NetworkManager.Send(packetWriter, PacketChannel.Main, true, false);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        if (sender.AmHost)
        {
            ReplantedLobby.ResetLobby();
        }
    }
}
