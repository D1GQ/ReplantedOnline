using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Modules.Replanted.Panel;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Utilities.MelonLoader;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Packet;

[RegisterPacket(PacketType.RemoveClient)]
internal sealed class RemoveClientPacket : IPacketMessage<ID, BanReason>
{
    /// <inheritdoc/>
    public void Send(ID clientId, BanReason banReason)
    {
        var packetWriter = NetworkManager.StartPacket(PacketType.RemoveClient);
        packetWriter.WriteEnum(banReason);
        NetworkManager.EndPacketAndSendTo(clientId, packetWriter, PacketChannel.Main, true);
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader, bool local)
    {
        if (local)
        {
            return;
        }

        if (sender.AmHost && !ReplantedLobby.AmLobbyHost())
        {
            var reason = packetReader.ReadEnum<BanReason>();
            ReplantedLobby.LeaveLobby(() =>
            {
                CustomPopupPanel.ShowLocalized("$POPUP_HEADER_DISCONNECTED", "$POPUP_DISCONNECTED_BY_HOST");
            });
            ReplantedOnlineMod.Logger.Msg(typeof(NetworkManager), "P2P closed by host");
        }
    }
}
