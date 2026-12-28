using ReplantedOnline.Network.Discord;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Interfaces.Network;

/// <summary>
/// Defines matchmaking operations for creating, joining, and managing lobbies.
/// </summary>
internal interface ILobbyMatchmaking
{
    /// <summary>
    /// Gets the network transport used for lobby communication.
    /// </summary>
    INetworkTransport NetworkTransport { get; }

    /// <summary>
    /// Creates a new lobby with the specified maximum number of players.
    /// </summary>
    /// <param name="maxPlayers">The maximum number of players allowed in the lobby.</param>
    void CreateLobby(int maxPlayers);

    /// <summary>
    /// Joins an existing lobby matching the specified query.
    /// </summary>
    /// <param name="query">The query used to locate the lobby to join.</param>
    void JoinLobby(LobbyQuery query);

    /// <summary>
    /// Leaves the specified lobby.
    /// </summary>
    /// <param name="lobbyId">The identifier of the lobby to leave.</param>
    void LeaveLobby(ID lobbyId);

    /// <summary>
    /// Generates a shareable game code for the specified lobby.
    /// </summary>
    /// <param name="lobbyId">The identifier of the lobby to generate a game code for.</param>
    /// <returns>A game code string that can be used to join the lobby.</returns>
    string GenerateGameCode(ID lobbyId);

    /// <summary>
    /// Updates the joinable state of the current lobby.
    /// </summary>
    /// <param name="override">Optional override value for the joinable state. If not provided, the joinable state is automatically determined based on whether the game has started.</param>
    /// <returns>The game code for the lobby.</returns>
    internal void UpdateLobbyJoinable(bool? @override = null)
    {
        if (!ReplantedLobby.NetworkTransport.TryGet(out var networkTransport) || !ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        if (@override != null)
        {
            lobbyData.LobbyJoinable.Value = @override.Value;
            NetworkTransport!.SetLobbyJoinable(lobbyData.LobbyId, @override.Value);
            DiscordManager.SetJoinable(@override.Value);
            return;
        }

        bool canJoin = !lobbyData.HasStarted.Value;
        lobbyData.LobbyJoinable.Value = canJoin;
        networkTransport.SetLobbyJoinable(lobbyData.LobbyId, canJoin);
        DiscordManager.SetJoinable(canJoin);
    }

    /// <summary>
    /// Represents a key value query used to find a lobby to join.
    /// </summary>
    /// <param name="Key">The key to match on.</param>
    /// <param name="Value">The value associated with the key.</param>
    internal record LobbyQuery(string Key, string Value);
}