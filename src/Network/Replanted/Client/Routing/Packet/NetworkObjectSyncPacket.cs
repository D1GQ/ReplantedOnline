using MelonLoader;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Network.Replanted.Serialization.Messages;
using ReplantedOnline.Utilities.MelonLoader;
using System.Collections;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.NetworkObjectSync, false)]
internal sealed class NetworkObjectSyncPacket : IPacketMessage
{
    /// <inheritdoc/>
    public void Send()
    {
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        MelonCoroutines.Start(CoWaitForNetworkObjectSync(sender, packetReader));
    }

    private static IEnumerator CoWaitForNetworkObjectSync(ReplantedClientData sender, PacketReader packetReader)
    {
        var packet = PacketReader.Get(packetReader.GetSubpacketBytes());
        var message = Message<NetworkObjectSyncMessage>.Singleton.Deserialize(packet);

        try
        {
            while (ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            {
                if (lobbyData.NetworkObjectsSpawned.TryGetValue(message.NetworkId, out var networkObj))
                {
                    if (networkObj.OwnerId != sender.ClientId)
                    {
                        ReplantedOnlineMod.Logger.Warning(typeof(NetworkObjectSyncPacket), $"Sync rejected: {sender.Name} is not owner of NetworkObject {message.NetworkId}");
                        break;
                    }

                    networkObj.SyncedBits.DirtyBits = message.DirtyBits;
                    networkObj.Deserialize(packet, message.Init);
                    break;
                }

                yield return null;
            }
        }
        finally
        {
            packet.Recycle();
        }
    }
}
