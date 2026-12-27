using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Network.Replanted.Client.Routing.Packet;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Structs.Replanted;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Rpc;

[RegisterRpc(RpcType.SyncSeedPacket)]
internal sealed class SyncSeedPacketRpc : IRpcMessage<SeedType>
{
    /// <inheritdoc/>
    public void Send(SeedType seedType)
    {
        var seedPacket = Instances.GameplayActivity.Board.SeedBanks.LocalItem().SeedPackets.FirstOrDefault(packet => packet.mPacketType == seedType);
        if (seedPacket == null)
            return;

        var packetWriter = PacketWriter.Get();
        packetWriter.WriteEnum(seedType);
        packetWriter.WritePackedInt(seedPacket.Index);
        NetworkManager.Packet<RpcPacket>.Singleton.Send(RpcType.SyncSeedPacket, packetWriter);
        packetWriter.Recycle();
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader)
    {
        // Read the seed type from the packet
        var seedType = packetReader.ReadEnum<SeedType>();
        var seedIndex = packetReader.ReadPackedInt();
        if (Instances.GameplayActivity.Board.SeedBanks.OpponentItem().SeedPackets.Count < seedIndex)
            return;

        var seedPacket = Instances.GameplayActivity.Board.SeedBanks.OpponentItem().SeedPackets[seedIndex];

        if (seedPacket != null)
        {
            if (seedPacket.mPacketType == CustomSeedType.HiddenSeedPacket)
            {
                seedPacket.PacketType = seedType;
            }
            seedPacket.mActive = true;
            seedPacket.mActive = false;
            seedPacket.mRefreshTime = VersusGameplayManager.GetSeedPacketRefreshTime(seedType);
            seedPacket.mRefreshing = true;
        }
    }
}
