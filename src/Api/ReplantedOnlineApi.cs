using MelonLoader;
using ReplantedOnline.Api.Events;
using ReplantedOnline.Attributes.Hook;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Modules.Modded;
using ReplantedOnline.Utilities.MelonLoader;

namespace ReplantedOnline.Api;

/// <summary>
/// Main entry point for the Replanted Online API, providing mod registration
/// and access to the shared event manager.
/// </summary>
public static class ReplantedOnlineApi
{
    private static readonly List<RegisteredMelonMod> RegisteredMelonMods = [];

    internal static ModList ModList { get; private set; } = new();

    /// <summary>
    /// Attempts to register a MelonMod with the Replanted Online API.
    /// </summary>
    /// <param name="melonMod">The MelonMod instance to register.</param>
    /// <param name="registeredMelonMod">
    /// When this method returns <see langword="true"/>, contains the newly created
    /// <see cref="RegisteredMelonMod"/> wrapper; otherwise, <see langword="null"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the mod was successfully registered;
    /// <see langword="false"/> if a mod with the same name is already registered.
    /// </returns>
    public static bool TryRegisterMod(MelonMod melonMod, out RegisteredMelonMod registeredMelonMod)
    {
        if (RegisteredMelonMods.Any(rmm => rmm.MelonMod.Info.Name == melonMod.Info.Name))
        {
            registeredMelonMod = null!;
            return false;
        }

        registeredMelonMod = new RegisteredMelonMod(melonMod);
        var assembly = melonMod.MelonAssembly.Assembly;
        AutoRegisterAttribute.RegisterFrom(assembly);
        MethodAutoHookAttribute.InstallFrom(assembly);
        RegisteredMelonMods.Add(registeredMelonMod);
        ReplantedOnlineMod.AuthorizedMods.Add(melonMod.Info.Name);
        ModList = new(RegisteredMelonMods);

        ReplantedOnlineMod.Logger.Msg(typeof(ReplantedOnlineApi), $"Successfully registered {melonMod.Info.Name} {melonMod.Info.SemanticVersion} for ReplantedOnlineApi");

        return true;
    }

    /// <summary>
    /// The shared event manager used to subscribe to and raise gameplay events.
    /// </summary>
    public static readonly ROEventManager EventManager = new();

    /// <summary>
    /// Wraps a registered <see cref="MelonMod"/> along with its assigned global identifier.
    /// </summary>
    /// <param name="melonMod">The MelonMod instance being registered.</param>
    public class RegisteredMelonMod(MelonMod melonMod)
    {
        /// <summary>
        /// The underlying MelonMod instance.
        /// </summary>
        public readonly MelonMod MelonMod = melonMod;

        /// <summary>
        /// The global identifier uniquely identifying this registered mod.
        /// </summary>
        public readonly GlobalIdentifier Gid =
            new($"{melonMod.Info.Name.ToLower()}_{melonMod.Info.SemanticVersion.ToString().ToLower()}_mod".Replace(" ", "_"),
                ReplantedOnlineMod.Constants.Assets.REGISTERED_MELON_MOD_GID_TYPE);
    }
}