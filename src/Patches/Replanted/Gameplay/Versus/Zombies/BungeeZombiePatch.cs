using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Network.Replanted.Client;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Zombies;

[HarmonyPatch]
internal static class BungeeZombiePatch
{
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.PickBungeeZombieTarget))]
    [HarmonyPrefix]
    private static bool Zombie_PickBungeeZombieTarget_Prefix()
    {
        // Prevents Bungee Zombies from picking random targets
        if (ReplantedLobby.AmInLobby())
        {
            return false;
        }

        return true;
    }
}
