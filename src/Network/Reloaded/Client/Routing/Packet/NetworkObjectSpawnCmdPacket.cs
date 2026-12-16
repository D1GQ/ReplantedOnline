using Il2CppReloaded.Gameplay;
using ReplantedOnline.Api;
using ReplantedOnline.Api.Events;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Network.Reloaded.Client.Object;
using ReplantedOnline.Network.Reloaded.Client.Object.Gameplay;
using ReplantedOnline.Network.Reloaded.Serialization;
using ReplantedOnline.Network.Reloaded.Serialization.Messages;
using ReplantedOnline.Utilities.MelonLoader;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Reloaded.Client.Routing.Packet;

[RegisterPacket(PacketType.NetworkObjectSpawnCmd)]
internal sealed class NetworkObjectSpawnCmdPacket : IPacketMessage<NetworkObject>
{
    /// <inheritdoc/>
    public void Send(NetworkObject networkObj)
    {
        if (ReloadedLobby.AmLobbyHost())
            return;

        PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.NetworkObjectSpawnCmd);
        Message<NetworkObjectSpawnMessage>.Singleton.Serialize(packetWriter, networkObj);
        ReplantedOnlineMod.Logger.Msg(typeof(NetworkManager), $"Sent Spawn Network Object Request with ID: {networkObj.NetworkId} to host");
        NetworkManager.EndPacketAndSendTo(ReloadedLobby.LobbyData!.HostId, packetWriter, PacketChannel.Main, true);
    }

    /// <inheritdoc/>
    public void Receive(ReloadedClientData sender, PacketReader packetReader, bool local)
    {
        if (!ReloadedLobby.AmLobbyHost())
            return;

        var packet = PacketReader.Get(packetReader.GetSubpacketBytes());
        var message = Message<NetworkObjectSpawnMessage>.Singleton.Deserialize(packet);

        try
        {
            if (Validate(sender, message, packet))
            {
                PacketWriter packetWriter = NetworkManager.StartPacket(PacketType.NetworkObjectSpawn);
                packetWriter.AddBytesToBuffer(packetReader.GetSubpacketBytes());
                ReplantedOnlineMod.Logger.Msg(typeof(NetworkObjectSpawnCmdPacket), $"{sender.Name}: Is requesting to spawn network object {message.NetworkId}, Prefab: {message.PrefabId}");
                NetworkManager.EndPacketAndSend(packetWriter, PacketChannel.Main, true, true, sender.ClientId);
            }
            else
            {
                NetworkManager.Packet<NetworkObjectRejectPacket>.Singleton.Send(message.NetworkId, sender.ClientId);
            }
        }
        finally
        {
            packet.Recycle();
        }
    }

    private static bool Validate(ReloadedClientData sender, NetworkObjectSpawnMessage message, PacketReader packet)
    {
        if (sender.GetClientIndex() != message.NetworkId.ClientIndex)
            return false;

        if (!NetworkObject.NetworkPrefabs.TryGetValue(message.PrefabId, out var prefab))
            return false;

        if (prefab is PlantNetworked)
        {
            if (sender.Team != PlayerTeam.Plants)
                return false;

            SeedType seedType = packet.ReadEnum<SeedType>();
            SpawnType spawnType = packet.ReadEnum<SpawnType>();

            if (Plant.IsUpgrade(seedType))
                return false;

            var @args = new ROEventManager.PlantSpawningCmdEventArgs
            {
                SeedType = seedType,
                SpawnType = spawnType
            };
            var @event = ReplantedOnlineApi.EventManager.PlantSpawningCmdEvent.Handle(@args);

            if (@event.Cancel)
                return false;
        }
        else if (prefab is ZombieNetworked)
        {
            ZombieType zombieType = packet.ReadEnum<ZombieType>();
            SpawnType spawnType = packet.ReadEnum<SpawnType>();

            var @args = new ROEventManager.ZombieSpawningCmdEventArgs
            {
                ZombieType = zombieType,
                SpawnType = spawnType
            };
            var @event = ReplantedOnlineApi.EventManager.ZombieSpawningCmdEvent.Handle(@args);

            if (@event.Cancel)
                return false;

            if (sender.Team == PlayerTeam.Plants)
            {
                if (zombieType is not (ZombieType.Imp or ZombieType.BackupDancer or ZombieType.Bobsled))
                    return false;
            }
            else if (sender.Team != PlayerTeam.Zombies)
            {
                return false;
            }
        }
        else
        {
            return false; // unknown prefab type
        }

        return true;
    }
}
