using MelonLoader;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Client.Object;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Network.Replanted.Serialization.Messages;
using ReplantedOnline.Utilities.MelonLoader;
using System.Collections;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.NetworkObjectDespawn)]
internal sealed class NetworkObjectDespawnPacket : IPacketMessage<NetworkObject, bool>
{
    /// <inheritdoc/>
    public void Send(NetworkObject networkObj, bool waitToBeReady)
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.NetworkObjectDespawn);
        Message<NetworkObjectDespawnMessage>.Singleton.Serialize(packetWriter, networkObj, waitToBeReady);
        ReplantedOnlineMod.Logger.Msg(typeof(NetworkManager), $"Sent Despawn Network Object  : {networkObj.NetworkId}");
        NetworkManager.EndPacketAndSend(packetWriter, PacketChannel.Main, true, false);

        lobbyData.OnNetworkObjectDespawn(networkObj);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        MelonCoroutines.Start(CoWaitForNetworkDespawn(sender, packetReader));
    }

    private static IEnumerator CoWaitForNetworkDespawn(ReplantedClientData sender, PacketReader packetReader)
    {
        var packet = PacketReader.Get(packetReader.GetSubpacketBytes());
        var message = Message<NetworkObjectDespawnMessage>.Singleton.Deserialize(packet);

        try
        {
            while (ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            {
                if (lobbyData.NetworkObjectsSpawned.TryGetValue(message.NetworkId, out var networkObj))
                {
                    if (networkObj.OwnerId == sender.ClientId || sender.AmHost)
                    {
                        if (!networkObj.AmChild)
                        {
                            while (message.WaitToBeReady && !networkObj.IsReadyToDespawn)
                            {
                                yield return null;
                            }

                            lobbyData.OnNetworkObjectDespawn(networkObj);
                            UnityEngine.Object.Destroy(networkObj.gameObject);
                            ReplantedOnlineMod.Logger.Msg(typeof(NetworkObjectDespawnPacket), $"Despawned NetworkObject from {sender.Name}: {message.NetworkId}");
                        }
                        else
                        {
                            ReplantedOnlineMod.Logger.Error(typeof(NetworkObjectDespawnPacket), $"{sender.Name} Client requested to despawn child network object {message.NetworkId}, only the parent can be despawned!");
                        }
                    }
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
