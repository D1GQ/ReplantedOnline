using MelonLoader;
using ReplantedOnline.Api.Events;
using ReplantedOnline.Attributes.Hook;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Modules.Modded;
using ReplantedOnline.Utilities.MelonLoader;

namespace ReplantedOnline.Api;

public static class ReplantedOnlineApi
{
    private const int REGISTERED_MELON_MOD_GID_TYPE = 0;

    private static List<RegisteredMelonMod> registeredMelonMods = [];

    internal static ModList ModList { get; private set; } = new();

    public static bool TryRegisterMod(MelonMod melonMod, out RegisteredMelonMod registeredMelonMod)
    {
        if (registeredMelonMods.Any(rmm => rmm.MelonMod.Info.Name == melonMod.Info.Name))
        {
            registeredMelonMod = null!;
            return false;
        }

        registeredMelonMod = new RegisteredMelonMod(melonMod);
        var assembly = melonMod.MelonAssembly.Assembly;
        AutoRegisterAttribute.RegisterFrom(assembly);
        MethodAutoHookAttribute.InstallFrom(assembly);
        registeredMelonMods.Add(registeredMelonMod);
        ReplantedOnlineMod.AuthorizedMods.Add(melonMod.Info.Name);
        ModList = new(registeredMelonMods);

        ReplantedOnlineMod.Logger.Msg(typeof(ReplantedOnlineApi), $"Successfully registered {melonMod.Info.Name} {melonMod.Info.SemanticVersion} for ReplantedOnlineApi");

        return true;
    }

    public static readonly ROEventManager EventManager = new();

    public class RegisteredMelonMod(MelonMod melonMod)
    {
        public readonly MelonMod MelonMod = melonMod;
        public readonly GlobalIdentifier Gid =
            new($"{melonMod.Info.Name.ToLower()}_{melonMod.Info.SemanticVersion.ToString().ToLower()}_mod".Replace(" ", "_"), REGISTERED_MELON_MOD_GID_TYPE);
    }
}
