using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client.Routing.Packet;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Rpc;

[RegisterRpc(RpcType.DisplayEventTitleRpc)]
internal sealed class DisplayEventTitleRpc : IRpcMessage<ArenaEvents.EventTitle>
{
    /// <inheritdoc/>
    public void Send(ArenaEvents.EventTitle title)
    {
        var packetWriter = PacketWriter.Get();
        packetWriter.WriteEnum(title);
        NetworkManager.Packet<RpcPacket>.Singleton.Send(RpcType.DisplayEventTitleRpc, packetWriter);
        packetWriter.Recycle();
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader)
    {
        if (sender.AmHost)
        {
            var title = packetReader.ReadEnum<ArenaEvents.EventTitle>();
            ArenaEvents.DisplayEventTitle(title);
        }
    }
}