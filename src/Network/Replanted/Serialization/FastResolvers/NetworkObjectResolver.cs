using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Client.Object;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Serialization.FastResolvers;

[RegisterFastPacketResolver]
internal class NetworkObjectResolver : IFastPacketResolver<NetworkObject>
{
    /// <inheritdoc/>
    public bool CanResolve(Type type) => typeof(NetworkObject).IsAssignableFrom(type);

    /// <inheritdoc/>
    public void Serialize(PacketWriter packetWriter, NetworkObject value) => packetWriter.WriteNetworkObject(value);

    /// <inheritdoc/>
    public NetworkObject Deserialize(PacketReader packetReader, Type type) => packetReader.ReadNetworkObject();
}
