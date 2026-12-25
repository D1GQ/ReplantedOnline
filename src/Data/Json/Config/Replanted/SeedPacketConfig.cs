using ReplantedOnline.Data.Json.Converters;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Structs;
using System.Text.Json.Serialization;

namespace ReplantedOnline.Data.Json.Config.Replanted;

/// <summary>
/// Configuration data for a specific seed packet in the versus mode.
/// </summary>
internal abstract class SeedPacketConfig : JsonObject, INetworkConfigSerializable
{
    /// <summary>
    /// Gets the sun cost required to use this seed packet.
    /// </summary>
    public int Cost { get; set; }

    /// <summary>
    /// Gets the sun cost surplus for nocturnal plants during the night.
    /// </summary>
    public int NocturnalCostSurplus { get; set; } = 0;

    /// <summary>
    /// Gets the base cooldown time in seconds before this seed packet can be used again.
    /// </summary>
    [JsonConverter(typeof(IntTimeConverter))]
    public IntTime RefreshTime { get; set; }

    /// <summary>
    /// Gets the cooldown time in seconds during Sudden Death mode.
    /// </summary>
    [JsonConverter(typeof(IntTimeConverter))]
    public IntTime SuddenDeathRefresh { get; set; }

    /// <inheritdoc/>
    public virtual void Serialize(PacketWriter packetWriter)
    {
        packetWriter.WritePackedInt(Cost);
        packetWriter.WritePackedInt(NocturnalCostSurplus);
        packetWriter.WritePackedInt(RefreshTime);
        packetWriter.WritePackedInt(SuddenDeathRefresh);
    }

    /// <inheritdoc/>
    public virtual void Deserialize(PacketReader packetReader)
    {
        Cost = packetReader.ReadPackedInt();
        NocturnalCostSurplus = packetReader.ReadPackedInt();
        RefreshTime = IntTime.FromGameValue(packetReader.ReadPackedInt());
        SuddenDeathRefresh = IntTime.FromGameValue(packetReader.ReadPackedInt());
    }
}