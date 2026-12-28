using ReplantedOnline.Data.Network;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Modules.Modded;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Network.Replanted.Client;

/// <summary>
/// Represents a networked client in ReplantedOnline, managing ID, client information,
/// and network state for players connected via P2P.
/// </summary>
public sealed class ReplantedClientData
{
    /// <summary>
    /// Initializes a new instance of the ReloadedClientData class.
    /// </summary>
    /// <param name="id">The ID of the client.</param>
    public ReplantedClientData(ID id)
    {
        ClientId = id;
        if (ReplantedLobby.NetworkTransport.TryGet(out var networkTransport))
        {
            Name = networkTransport.GetMemberName(id);
            AmLocal = id == networkTransport.LocalClientId;
        }
        else
        {
            Name = "???";
            AmLocal = false;
        }
        if (AmLocal)
        {
            LocalClient.Value = this;
        }

        Ready = new(id, nameof(Ready), false);
        ReceivedConfig = new(id, nameof(ReceivedConfig), false)
        {
            Value = AmHost
        };
    }

    /// <summary>
    /// Gets or sets a value indicating whether the player is loaded and ready.
    /// </summary>
    public ClientVar<bool> Ready { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the player has received the host versus mode config.
    /// </summary>
    public ClientVar<bool> ReceivedConfig { get; }

    /// <summary>
    /// Get the local ReloadedClientData
    /// </summary>
    public static readonly NullableVar<ReplantedClientData> LocalClient = new();

    /// <summary>
    /// The ID of this client.
    /// </summary>
    public ID ClientId { get; }

    /// <summary>
    /// The display name of this client.
    /// </summary>
    public readonly string Name = "Player";

    /// <summary>
    /// Gets whether this client represents the local player.
    /// </summary>
    public bool AmLocal { get; }

    /// <summary>
    /// Gets whether this client is the host of the current lobby.
    /// </summary>
    public bool AmHost => ReplantedLobby.AmLobbyHost(ClientId);

    /// <summary>
    /// The team that the player is on.
    /// </summary>
    public PlayerTeam Team;

    /// <summary>
    /// Gets the 1-based index of this client within the lobby's client list.
    /// </summary>
    /// <returns>
    /// The 1-based index of this client if found; otherwise, <see cref="byte.MaxValue"/>.
    /// </returns>
    public byte GetClientIndex()
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return byte.MinValue;

        byte index = 1;
        foreach (var client in lobbyData.AllClients.Values)
        {
            if (client == this)
            {
                return index;
            }
            index++;
        }

        return byte.MaxValue;
    }

    /// <summary>
    /// Gets the plants ReloadedClientData
    /// </summary>
    public static ReplantedClientData? GetPlantClient()
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
        {
            return null;
        }

        foreach (var client in lobbyData.AllClients.Values)
        {
            if (client.Team == PlayerTeam.Plants)
            {
                return client;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the zombies ReloadedClientData
    /// </summary>
    public static ReplantedClientData? GetZombieClient()
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
        {
            return null;
        }

        foreach (var client in lobbyData.AllClients.Values)
        {
            if (client.Team == PlayerTeam.Zombies)
            {
                return client;
            }
        }

        return null;
    }
}