using Il2CppReloaded.Gameplay;
using ReplantedOnline.Modules.Reloaded.Versus;
using ReplantedOnline.Network.Reloaded.Client;
using ReplantedOnline.Utilities.MelonLoader;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Api;

/// <summary>
/// Small public surface for other MelonLoader mods that add their own plants.
/// <para>
/// In an online match the plant player owns every plant: they run its logic and fire, damage and kill on their side.
/// The other player only has a mirrored copy of each plant, which is driven by network events. A mod with custom plant
/// behavior needs to know which of the two it is looking at (<see cref="IsRemotePlant"/>), to tell the copy what
/// happened (<see cref="SendPlantEvent"/>, <see cref="PlantEventReceived"/>), and to keep a plant that refuses to die
/// (a wall that revives) alive on both sides (<see cref="PlantDying"/>).
/// </para>
/// </summary>
public static class ReplantedOnlineApi
{
    /// <summary>
    /// Version of this API. Raised when something here changes in a way that can break callers.
    /// </summary>
    public const int ApiVersion = 1;

    /// <summary>
    /// Gets whether the local player is in an online lobby (a match, or the lobby that leads to one).
    /// </summary>
    public static bool IsInOnlineMatch => ReloadedLobby.AmInLobby();

    /// <summary>
    /// Gets whether the local player is the plant player of the current online match. False when offline.
    /// </summary>
    public static bool IsPlantSide => IsInOnlineMatch && VersusState.AmPlantSide;

    /// <summary>
    /// Gets whether the plant is a mirrored copy of a plant owned by the other player. A mirrored plant must not run
    /// its own gameplay logic (fire, deal damage, change health, die): the owner does that and tells this side with events.
    /// False offline, and false for plants the local player owns.
    /// </summary>
    /// <param name="plant">The plant to check.</param>
    public static bool IsRemotePlant(Plant plant)
    {
        if (plant == null || !IsInOnlineMatch)
            return false;

        var plantNetworked = plant.GetNetworked();
        return plantNetworked != null && !plantNetworked.AmOwner;
    }

    /// <summary>
    /// Gets whether the plant is on the network and owned by the local player.
    /// </summary>
    /// <param name="plant">The plant to check.</param>
    public static bool IsLocallyOwnedPlant(Plant plant)
    {
        if (plant == null || !IsInOnlineMatch)
            return false;

        var plantNetworked = plant.GetNetworked();
        return plantNetworked != null && plantNetworked.AmOwner;
    }

    /// <summary>
    /// Sends a small custom event from the owner of a plant to its mirrored copy on the other player's side, where
    /// <see cref="PlantEventReceived"/> is raised. Only the owner can send. Nothing is raised locally.
    /// </summary>
    /// <param name="plant">The plant, which the local player must own.</param>
    /// <param name="eventId">An id chosen by the calling mod. Mods share this event, so use a value that is unlikely to collide, or put your own tag in <paramref name="data"/>.</param>
    /// <param name="data">Optional payload. Keep it small.</param>
    /// <returns>True if the event was sent; false when offline, when the plant is not networked, not owned by the local player, or dying.</returns>
    public static bool SendPlantEvent(Plant plant, int eventId, byte[]? data = null)
    {
        if (plant == null || !IsInOnlineMatch)
            return false;

        var plantNetworked = plant.GetNetworked();
        if (plantNetworked == null || !plantNetworked.AmOwner || plantNetworked.Dying)
            return false;

        plantNetworked.RpcPluginEvent(eventId, data ?? []);
        return true;
    }

    /// <summary>
    /// Raised on the receiving side when the owner of a plant calls <see cref="SendPlantEvent"/>. Arguments: the
    /// mirrored plant, the event id and the payload (empty if none was sent).
    /// </summary>
    public static event Action<Plant, int, byte[]>? PlantEventReceived;

    /// <summary>
    /// Raised on the plant player's side when a networked plant is about to die. A handler that returns true keeps the
    /// plant alive on both sides: nothing is sent to the other player and the game's own Die is skipped. Use it for a
    /// plant that is meant to survive being destroyed. The handler is also called for a shovelled plant (that plant
    /// still has health left), so check <c>plant.mPlantHealth</c> to tell a destroyed plant from a removed one.
    /// </summary>
    public static event Func<Plant, bool>? PlantDying;

    internal static void RaisePlantEvent(Plant? plant, int eventId, byte[] data)
    {
        var handlers = PlantEventReceived;
        if (plant == null || handlers == null)
            return;

        foreach (var handler in handlers.GetInvocationList())
        {
            try
            {
                ((Action<Plant, int, byte[]>)handler)(plant, eventId, data);
            }
            catch (Exception e)
            {
                ReplantedOnlineMod.Logger.Error(typeof(ReplantedOnlineApi), $"A PlantEventReceived handler threw: {e}");
            }
        }
    }

    internal static bool RaisePlantDying(Plant plant)
    {
        var handlers = PlantDying;
        if (handlers == null)
            return false;

        foreach (var handler in handlers.GetInvocationList())
        {
            try
            {
                if (((Func<Plant, bool>)handler)(plant))
                    return true;
            }
            catch (Exception e)
            {
                ReplantedOnlineMod.Logger.Error(typeof(ReplantedOnlineApi), $"A PlantDying handler threw: {e}");
            }
        }

        return false;
    }
}
