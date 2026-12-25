using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Serialization.FastResolvers;

[RegisterFastPacketResolver]
internal class IDResolver : IFastPacketResolver<ID>
{
    /// <inheritdoc/>
    public bool CanResolve(Type type) => type == typeof(ID);

    /// <inheritdoc/>
    public void Serialize(PacketWriter packetWriter, ID value) => packetWriter.WriteID(value);

    /// <inheritdoc/>
    public ID Deserialize(PacketReader packetReader, Type type) => packetReader.ReadID();
}
