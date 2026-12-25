using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Patches.Replanted.Gameplay.Versus.Zombies;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.ZombieComponents;

/// <inheritdoc/>
[RegisterNetworkComponent(ZombieType.Imp)]
internal sealed class ImpNetworkComponent : ZombieNetworkComponent
{
    internal float ImpRandomArc;

    public sealed override void Serialize(PacketWriter packetWriter, bool init)
    {
        if (init)
        {
            GargantuarZombiePatch.ImpSerialize(Net, packetWriter);
        }

        base.Serialize(packetWriter, init);
    }

    public sealed override void Deserialize(PacketReader packetReader, bool init)
    {
        if (init)
        {
            GargantuarZombiePatch.ImpDeserialize(Net, packetReader);
        }

        base.Deserialize(packetReader, init);
    }
}
