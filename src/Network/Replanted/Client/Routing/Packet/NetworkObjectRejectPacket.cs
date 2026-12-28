using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Network.Replanted.Serialization.Messages;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Utilities.MelonLoader;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.NetworkObjectReject)]
internal sealed class NetworkObjectRejectPacket : IPacketMessage<NetworkIdentifier, ID>
{
    /// <inheritdoc/>
    public void Send(NetworkIdentifier networkId, ID owner)
    {
        if (owner.GetClientData()?.AmLocal == true)
            return;

        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.NetworkObjectReject);
        Message<NetworkObjectRejectMessage>.Singleton.Serialize(packetWriter, networkId);
        ReplantedOnlineMod.Logger.Msg(typeof(NetworkManager), $"Sent Reject Network Object with ID: {networkId}, Owner: {owner}");
        NetworkManager.EndPacketAndSendTo(owner, packetWriter, PacketChannel.Main, true);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        if (!sender.AmHost)
            return;

        var packet = PacketReader.Get(packetReader.GetSubpacketBytes());
        var message = Message<NetworkObjectRejectMessage>.Singleton.Deserialize(packet);

        try
        {
            if (ReplantedLobby.LobbyData.TryGet(out var lobbyData) &&
                lobbyData.NetworkObjectsSpawned.TryGetValue(message.NetworkId, out var networkObj))
            {
                networkObj.OnRejected();
                UnityEngine.Object.Destroy(networkObj);
                lobbyData.OnNetworkObjectDespawn(networkObj);
                ReplantedOnlineMod.Logger.Msg(typeof(NetworkObjectRejectPacket), $"Network Object({message.NetworkId}) rejected by host!");
            }
        }
        finally
        {
            packet.Recycle();
        }
    }
}
