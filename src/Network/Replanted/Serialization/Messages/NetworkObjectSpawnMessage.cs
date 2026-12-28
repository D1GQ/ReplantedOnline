using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.MonoScripts.Unity;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Object;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Serialization.Messages;

/// <summary>
/// Represents a message for spawning network objects across clients.
/// </summary>
internal readonly struct NetworkObjectSpawnMessage : IMessage<NetworkObjectSpawnMessage, NetworkObject>
{
    /// <summary>
    /// Gets the ID of the client who owns the spawned network object.
    /// </summary>
    public ID OwnerId { get; private init; }

    /// <summary>
    /// Gets the unique network identifier assigned to the spawned object.
    /// </summary>
    public NetworkIdentifier NetworkId { get; private init; }

    /// <summary>
    /// Gets the prefab identifier for the network object to spawn.
    /// </summary>
    public byte PrefabId { get; private init; }

    /// <summary>
    /// Serializes a NetworkObject instance into a spawn packet for network transmission.
    /// </summary>
    /// <param name="packetWriter">The packet writer to write the serialized data to.</param>
    /// <param name="networkObj">The network object instance to serialize.</param>
    public void Serialize(PacketWriter packetWriter, NetworkObject networkObj)
    {
        networkObj.gameObject.name = networkObj.GetObjectName();

        packetWriter.WriteID(networkObj.OwnerId);
        packetWriter.WriteNetworkId(networkObj.NetworkId);
        if (RuntimePrefab.Prefabs.TryGetValue(networkObj.GUID, out var prefab) && prefab is NetworkObject netprefab)
        {
            packetWriter.WriteByte(netprefab.PrefabId);
        }
        else
        {
            throw new Exception($"[NetworkSpawnPacket] Unable to find prefab by GUID: {networkObj.GUID}");
        }

        ReplantedLobby.LobbyData.Value?.OnNetworkObjectSpawn(networkObj);
        networkObj.Serialize(packetWriter, true);

        var count = Math.Min(networkObj.ChildNetworkObjects.Count, ReplantedOnlineMod.Constants.Network.MAX_NETWORK_CHILDREN - 1);
        packetWriter.WritePackedInt(count);
        if (count > 0)
        {
            var nextId = networkObj.NetworkId;
            for (int i = 0; i < count; i++)
            {
                var child = networkObj.ChildNetworkObjects[i];
                child.OwnerId = networkObj.OwnerId;
                nextId = nextId.Next();
                child.NetworkId = nextId;
                ReplantedLobby.LobbyData.Value?.OnNetworkObjectSpawn(child);
                child.Serialize(packetWriter, true);
            }
        }
    }

    /// <summary>
    /// Deserializes a NetworkSpawnPacket from incoming network data.
    /// </summary>
    /// <param name="packetReader">The packet reader containing the spawn packet data.</param>
    /// <returns>A new NetworkSpawnPacket instance with deserialized data.</returns>
    public NetworkObjectSpawnMessage Deserialize(PacketReader packetReader)
    {
        NetworkObjectSpawnMessage message = new()
        {
            OwnerId = packetReader.ReadID(),
            NetworkId = packetReader.ReadNetworkId(),
            PrefabId = packetReader.ReadByte(),
        };

        return message;
    }

    /// <summary>
    /// Deserializes a NetworkObject instance and its children from network packet data.
    /// </summary>
    public void DeserializeNetworkObject(NetworkObject networkObj, PacketReader packetReader)
    {
        ReplantedLobby.LobbyData.Value?.OnNetworkObjectSpawn(networkObj);
        networkObj.Deserialize(packetReader, true);
        networkObj.gameObject.name = networkObj.GetObjectName();

        int childCount = packetReader.ReadPackedInt();
        if (childCount > 0)
        {
            var nextId = networkObj.NetworkId;
            for (int i = 0; i < childCount; i++)
            {
                if (i >= ReplantedOnlineMod.Constants.Network.MAX_NETWORK_CHILDREN) break;

                var child = networkObj.ChildNetworkObjects[i];
                child.OwnerId = networkObj.OwnerId;
                nextId = nextId.Next();
                child.NetworkId = nextId;
                ReplantedLobby.LobbyData.Value?.OnNetworkObjectSpawn(child);
                child.Deserialize(packetReader, true);
            }
        }
    }
}