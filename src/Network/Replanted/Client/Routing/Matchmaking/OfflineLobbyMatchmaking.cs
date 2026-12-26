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
    /// <summary>
    /// Gets the network transport used for lobby communication.
    /// </summary>
    public INetworkTransport NetworkTransport { get; } = transport;

    /// <summary>
    /// Creates a new local offline lobby with the specified maximum number of players.
    /// Resets any existing lobby state and notifies the lobby lifecycle callbacks on the main thread.
    /// </summary>
    /// <param name="maxPlayers">The maximum number of players allowed in the lobby.</param>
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

    /// <summary>
    /// Joins a lobby. In offline mode this simply creates a new local lobby at the maximum lobby size,
    /// ignoring the supplied query.
    /// </summary>
    /// <param name="query">The query used to locate the lobby to join. Ignored in offline mode.</param>
    public void JoinLobby(ILobbyMatchmaking.LobbyQuery query) => CreateLobby(ReplantedLobby.MAX_LOBBY_SIZE);

    /// <summary>
    /// Leaves the specified lobby by resetting the local offline transport state.
    /// </summary>
    /// <param name="lobbyId">The identifier of the lobby to leave. Ignored in offline mode.</param>
    public void LeaveLobby(ID lobbyId) => transport.Reset();

    /// <summary>
    /// Generates a game code for the specified lobby.
    /// </summary>
    /// <param name="lobbyId">The identifier of the lobby to generate a game code for. Ignored in offline mode.</param>
    /// <returns>Always returns <c>"OFFLINE"</c>, since offline lobbies are not joinable.</returns>
    public string GenerateGameCode(ID lobbyId) => "OFFLINE";
}