using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Data.Network;

/// <summary>
/// Represents a synchronized client-owned variable shared between lobby members.
/// </summary>
/// <typeparam name="T">The type of the client variable.</typeparam>
public sealed class ClientVar<T> : SerializableVar<T> where T : notnull
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ClientVar{T}"/> class with a default value.
    /// </summary>
    /// <param name="clientId">The unique identifier of the client that owns this variable.</param>
    /// <param name="varName">The unique key used to identify this variable in the client data store. Spaces are converted to underscores.</param>
    /// <param name="defaultValue">The default value returned when no valid data is available or deserialization fails.</param>
    public ClientVar(ID clientId, string varName, T defaultValue)
    {
        _clientId = clientId;
        _varName = "client_var:" + varName.ToLower().Replace(' ', '_').Replace("_", "");
        DefaultValue = defaultValue;
    }

    private readonly ID _clientId;
    private readonly string _varName;

    /// <summary>
    /// Gets or sets the current value of the client variable.
    /// </summary>
    public T Value
    {
        get
        {
            return (T)Deserialize(
                ReplantedLobby.NetworkTransport.Value?.GetLobbyMemberData(
                    ReplantedLobby.LobbyData.Value?.LobbyId ?? ID.Null,
                    _clientId,
                    _varName) ?? default!,
                typeof(T));
        }
        set
        {
            if (ReplantedLobby.NetworkTransport.TryGet(out var networkTransport) &&
                ReplantedLobby.LobbyData.TryGet(out var lobbyData) &&
                ReplantedClientData.LocalClient.TryGet(out var localClient) && localClient.ClientId == _clientId)
            {
                networkTransport.SetLobbyMemberData(
                    lobbyData.LobbyId,
                    _varName,
                    Serialize(value!, typeof(T)));

                lobbyData.UpdateLobbyStates();
            }
        }
    }
}