using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Network.Replanted.Serialization.Messages;
using ReplantedOnline.Utilities.MelonLoader;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.Rpc)]
internal sealed class RpcPacket : IPacketMessage<RpcType, IPacket?, bool>
{
    /// <inheritdoc/>
    public void Send(RpcType rpc, IPacket? payload = null, bool receiveLocally = false)
    {
        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.Rpc);
        Message<RpcMessage>.Singleton.Serialize(packetWriter, rpc, payload);
        if (!ReplantedLobby.IsOffline())
        {
            ReplantedOnlineMod.Logger.Msg(typeof(NetworkManager), $"Sent RPC: {Enum.GetName(rpc)}");
        }
        NetworkManager.EndPacketAndSend(packetWriter, PacketChannel.Rpc, true, receiveLocally);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        var message = Message<RpcMessage>.Singleton.Deserialize(packetReader);

        var rpcMessage = RegisterRpc.GetInstanceFromLookup(message.RpcType);
        if (rpcMessage != null)
        {
            if (RegisterRpc.TryGetAttributeFromLookup(rpcMessage, out var attr))
            {
                if (attr.LogOnReceive)
                {
                    if (!local)
                    {
                        ReplantedOnlineMod.Logger.Msg(typeof(RpcPacket), $"Processing RPC from {sender.Name}: {message.RpcType}");
                    }
                }
            }

            rpcMessage.Receive(sender, packetReader);
        }
        else
        {
            ReplantedOnlineMod.Logger.Warning(typeof(RpcPacket), $"Unknown RPC from {sender.Name}: {message.RpcType}");
        }
    }
}
