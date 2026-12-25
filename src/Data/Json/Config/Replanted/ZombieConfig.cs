using Il2CppReloaded.Gameplay;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Utilities.Modded;
using System.Text.Json.Serialization;

namespace ReplantedOnline.Data.Json.Config.Replanted;

/// <summary>
/// Configuration data for a specific zombie type in the versus mode.
/// </summary>
internal sealed class ZombieConfig : SeedPacketConfig
{
    /// <summary>
    /// Gets the type of zombie this configuration applies to.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ZombieType Type { get; set; }

    /// <summary>
    /// Gets the base health of the zombie's body.
    /// </summary>
    public int BodyHealth { get; set; }

    /// <summary>
    /// Gets the health of the zombie's armor (if any).
    /// </summary>
    public int ArmorHealth { get; set; }

    /// <inheritdoc/>
    public override void Serialize(PacketWriter packetWriter)
    {
        packetWriter.WriteEnum(Type);
        packetWriter.WritePackedInt(BodyHealth);
        packetWriter.WritePackedInt(ArmorHealth);
        base.Serialize(packetWriter);
    }

    /// <inheritdoc/>
    public override void Deserialize(PacketReader packetReader)
    {
        Type = packetReader.ReadEnum<ZombieType>();
        BodyHealth = packetReader.ReadPackedInt();
        ArmorHealth = packetReader.ReadPackedInt();
        base.Deserialize(packetReader);
    }
}