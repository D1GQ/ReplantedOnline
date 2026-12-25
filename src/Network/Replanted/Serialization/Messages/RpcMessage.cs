using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Serialization.Messages;

/// <summary>
/// Represents a network message for invoking Remote Procedure Calls (RPCs) on a global handler.
/// </summary>
internal readonly struct RpcMessage : IMessage<RpcMessage, RpcType, IPacket?>
{
    /// <summary>
    /// Gets the delivery type for the RPC invocation.
    /// </summary>
    public RpcType RpcType { get; private init; }

    /// <summary>
    /// Serializes an RPC type enumeration into a packet for network transmission.
    /// </summary>
    /// <param name="packetWriter">The packet writer to write the serialized data to.</param>
    /// <param name="rpcType">The RPC type configuration to serialize.</param>
    /// <param name="payload">The packet payload.</param>
    public void Serialize(PacketWriter packetWriter, RpcType rpcType, IPacket? payload)
    {
        packetWriter.WriteEnum(rpcType);
        if (payload != null)
        {
            packetWriter.AddBytesToBuffer(payload.GetBytes());
        }
    }

    /// <summary>
    /// Deserializes an RPC type message from incoming network data.
    /// </summary>
    /// <param name="packetReader">The packet reader containing the RPC type data.</param>
    /// <returns>A new RpcMessage instance with deserialized data.</returns>
    public RpcMessage Deserialize(PacketReader packetReader)
    {
        RpcMessage message = new()
        {
            RpcType = packetReader.ReadEnum<RpcType>()
        };

        return message;
    }
}