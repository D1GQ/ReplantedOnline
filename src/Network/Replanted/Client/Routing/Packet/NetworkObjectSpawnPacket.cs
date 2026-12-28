using MelonLoader;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Modules.Unity;
using ReplantedOnline.Network.Replanted.Client.Object;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Network.Replanted.Serialization.Messages;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Utilities.MelonLoader;
using System.Collections;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.NetworkObjectSpawn)]
internal sealed class NetworkObjectSpawnPacket : IPacketMessage<NetworkObject, ID>
{
    /// <inheritdoc/>
    public void Send(NetworkObject networkObj, ID owner)
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        networkObj.OwnerId = owner;
        networkObj.NetworkId = lobbyData.NetworkIdPool.Allocate();

        if (!ReplantedLobby.AmLobbyHost())
        {
            NetworkManager.Packet<NetworkObjectSpawnCmdPacket>.Singleton.Send(networkObj);
            return;
        }

        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.NetworkObjectSpawn);
        Message<NetworkObjectSpawnMessage>.Singleton.Serialize(packetWriter, networkObj);
        ReplantedOnlineMod.Logger.Msg(typeof(NetworkManager), $"Sent Spawn Network Object with ID: {networkObj.NetworkId}, Owner: {owner}");
        NetworkManager.EndPacketAndSend(packetWriter, PacketChannel.Main, true, false);
    }

    /// <summary>
    /// Spawns all Active network objects to a new client
    /// </summary>
    /// <param name="targetId">The ID of the target client to receive the packet.</param>
    internal void SendNetworkObjectsTo(ID targetId)
    {
        if (!ReplantedLobby.AmLobbyHost() || !ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        if (lobbyData.NetworkObjectsSpawned.Count > 0)
        {
            PacketWriter packetWriter = PacketWriter.Get();
            try
            {
                foreach (var networkObj in lobbyData.NetworkObjectsSpawned.Values)
                {
                    if (networkObj.IsOnNetwork && !networkObj.AmChild)
                    {
                        NetworkManager.StartPacket(packetWriter, PacketType.NetworkObjectSpawn);
                        Message<NetworkObjectSpawnMessage>.Singleton.Serialize(packetWriter, networkObj);
                        NetworkManager.EndPacket(packetWriter);
                    }
                }
                ReplantedOnlineMod.Logger.Msg(typeof(NetworkManager), $"Sent Network Objects to {targetId}");
                NetworkManager.SendTo(targetId, packetWriter, PacketChannel.Buffered, true);
            }
            finally
            {
                packetWriter.Recycle();
            }
        }
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        if (!sender.AmHost)
            return;

        MelonCoroutines.Start(CoWaitForNetworkSpawn(sender, packetReader));
    }

    private static IEnumerator CoWaitForNetworkSpawn(ReplantedClientData sender, PacketReader packetReader)
    {
        var packet = PacketReader.Get(packetReader.GetSubpacketBytes());
        var message = Message<NetworkObjectSpawnMessage>.Singleton.Deserialize(packet);

        try
        {
            while (ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            {
                if (!lobbyData.ReadyForNetworkObjects)
                {
                    yield return null;
                    continue;
                }

                if (message.PrefabId == NetworkObject.NO_PREFAB_ID)
                {
                    ReplantedOnlineMod.Logger.Error(typeof(NetworkObjectSpawnPacket), "Serialized network object had a unset prefab id!");
                }
                else
                {
                    if (NetworkObject.NetworkPrefabs.TryGetValue(message.PrefabId, out var prefab))
                    {
                        var networkObj = prefab.Clone<NetworkObject>();
                        networkObj.OwnerId = message.OwnerId;
                        networkObj.NetworkId = message.NetworkId;
                        networkObj.transform.SetParent(GlobalGameObjects.NetworkObjectsGo.transform);
                        Message<NetworkObjectSpawnMessage>.Singleton.DeserializeNetworkObject(networkObj, packet);
                        networkObj.gameObject.SetActive(true);
                        networkObj.OnEnabled();
                        ReplantedOnlineMod.Logger.Msg(typeof(NetworkObjectSpawnPacket), $"Spawned prefab NetworkObject from {sender.Name}: {message.NetworkId}, Prefab: {message.PrefabId}");
                    }
                    else
                    {
                        ReplantedOnlineMod.Logger.Error(typeof(NetworkObjectSpawnPacket), $"Failed to spawn NetworkObject: Prefab ID {message.PrefabId} not found");
                    }
                }

                break;
            }
        }
        finally
        {
            packet.Recycle();
        }
    }
}
