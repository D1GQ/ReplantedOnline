using Il2CppSteamworks;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.MonoScripts.Unity;
using ReplantedOnline.Network.Replanted.Client.Routing.Transport;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Matchmaking;

/// <summary>
/// Matchmaking for <see cref="OfflineTransport"/>. Creating or joining gives you a local lobby.
/// </summary>
internal sealed class OfflineLobbyMatchmaking(OfflineTransport transport) : ILobbyMatchmaking
{
    public INetworkTransport NetworkTransport { get; } = transport;

    public void CreateLobby(int maxPlayers)
    {
        transport.Reset();
        transport.LobbyId = ID.CreateRandomULong();
        transport.MaxPlayers = maxPlayers;

        MainThreadDispatcher.Execute(() =>
        {
            var lobby = transport.CreateServerLobby();
            ReplantedLobby.OnLobbyCreatedCompleted(Result.OK, lobby);
            ReplantedLobby.OnLobbyEnteredCompleted(lobby);
        });
    }

    public void JoinLobby(ILobbyMatchmaking.LobbyQuery query) => CreateLobby(ReplantedLobby.MAX_LOBBY_SIZE);

    public void LeaveLobby(ID lobbyId) => transport.Reset();

    public string GenerateGameCode(ID lobbyId) => "OFFLINE";
}
