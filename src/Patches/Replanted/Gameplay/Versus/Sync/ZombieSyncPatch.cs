using HarmonyLib;
using Il2CppReloaded.Gameplay;
using ReplantedOnline.Api;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Patches.Replanted.Gameplay.Versus.Sync;

[HarmonyPatch]
internal static class ZombieSyncPatch
{
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.UpdateZombieWalking))]
    [HarmonyPrefix]
    private static void Zombie_UpdateZombieWalking_Prefix(Zombie __instance, ref float __state)
    {
        if (ReplantedLobby.AmInLobby())
        {
            __state = __instance.mPosX;
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.UpdateZombieWalking))]
    [HarmonyPostfix]
    private static void Zombie_UpdateZombieWalking_Postfix(Zombie __instance, float __state)
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (__instance.mPosX == __state)
                return;

            float distance = Math.Abs(__instance.mPosX - __state);
            __instance.mPosX = __state;
            if (__instance.TryGetNetworked<ZombieNetworked>(out var zombieNetworked))
            {
                zombieNetworked.LogicComponent.AddDistance(distance);
            }
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.UpdateAnimSpeed))]
    [HarmonyPrefix]
    private static void Zombie_UpdateAnimSpeed_Prefix(Zombie __instance, ref float? __state)
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (__instance.TryGetNetworked<ZombieNetworked>(out var zombieNetworked))
            {
                __state = __instance.mVelX;
                __instance.mVelX *= zombieNetworked.LogicComponent.VelocityMultiplier;
            }
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.UpdateAnimSpeed))]
    [HarmonyPostfix]
    private static void Zombie_UpdateAnimSpeed_Postfix(Zombie __instance, float? __state)
    {
        if (__state != null)
        {
            __instance.mVelX = __state.Value;
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.WalkIntoHouse))]
    [HarmonyPrefix]
    private static bool Zombie_WalkIntoHouse_Prefix(Zombie __instance)
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (VersusState.AmSynchronizeSide)
            {
                var zombieNetworked = __instance.GetNetworked();
                zombieNetworked?.RpcEnteringHouse(__instance.mPosX);
            }

            return false;
        }

        return true;
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.FindPlantTarget))]
    [HarmonyPostfix]
    private static void Zombie_FindPlantTarget_Postfix(Zombie __instance, ZombieAttackType theAttackType, ref Plant? __result)
    {
        if (theAttackType != ZombieAttackType.Chew)
            return;

        if (__instance.mZombieType is ZombieType.Gargantuar or ZombieType.RedeyeGargantuar)
            return;

        // Allow ladder climbing
        var gridX = __instance.mBoard.PixelToGridXKeepOnBoard(__instance.mPosX, __instance.mPosY);
        if (__instance.mBoard.GetLadderAt(gridX, __instance.mRow) != null)
            return;

        if (ReplantedLobby.AmInLobby())
        {
            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked == null)
                return;

            if (VersusState.AmSynchronizeSide)
            {
                if (__result != null)
                {
                    if (zombieNetworked.State is not ReplantedOnlineMod.Constants.Network.ObjectStates.ZOMBIE_CHEWING_PLANT_STATE)
                    {
                        zombieNetworked.State = ReplantedOnlineMod.Constants.Network.ObjectStates.ZOMBIE_CHEWING_PLANT_STATE;
                        zombieNetworked.RpcSetState(ReplantedOnlineMod.Constants.Network.ObjectStates.ZOMBIE_CHEWING_PLANT_STATE);
                    }
                }
                else
                {
                    if (zombieNetworked.State is ReplantedOnlineMod.Constants.Network.ObjectStates.ZOMBIE_CHEWING_PLANT_STATE)
                    {
                        zombieNetworked.State = null;
                        zombieNetworked.RpcSetState(ReplantedOnlineMod.Constants.Network.ObjectStates.NULL_STATE);
                    }
                }
            }
            else
            {
                if (__result != null)
                {
                    if (zombieNetworked.State is not ReplantedOnlineMod.Constants.Network.ObjectStates.ZOMBIE_CHEWING_PLANT_STATE)
                    {
                        __result = null;
                    }
                }
                else
                {
                    // Move zombie forward to synced pos
                    if (zombieNetworked.State is ReplantedOnlineMod.Constants.Network.ObjectStates.ZOMBIE_CHEWING_PLANT_STATE)
                    {
                        zombieNetworked.LogicComponent.InterpolatePosition();
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.PlayDeathAnim))]
    [HarmonyPrefix]
    private static bool Zombie_PlayDeathAnim_Prefix(Zombie __instance, DamageFlags theDamageFlags)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked != null)
            {
                if (VersusState.AmSynchronizeSide)
                {
                    var @event = ReplantedOnlineApi.EventManager.ZombieDieEvent.Handle(new(zombieNetworked, true));
                    if (@event.Cancel)
                    {
                        return false;
                    }

                    zombieNetworked.RpcDeath(theDamageFlags);
                }
                else
                {
                    if (!zombieNetworked.Dying)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.PlayDeathAnim))]
    internal static void PlayDeathAnimOriginal(this Zombie __instance, DamageFlags theDamageFlags)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.DieWithLoot))]
    [HarmonyPrefix]
    private static bool Zombie_DieWithLoot_Prefix(Zombie __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked != null)
            {
                if (VersusState.AmSynchronizeSide)
                {
                    var @event = ReplantedOnlineApi.EventManager.ZombieDieEvent.Handle(new(zombieNetworked, false));

                    if (@event.Cancel)
                    {
                        return false;
                    }

                    zombieNetworked.RpcDieLoot(true);
                }
                else
                {
                    if (!zombieNetworked.Dying)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.DieWithLoot))]
    internal static void DieWithLootOriginal(this Zombie __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.DieNoLoot))]
    [HarmonyPrefix]
    private static bool Zombie_DieNoLoot_Prefix(Zombie __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked != null)
            {
                if (VersusState.AmSynchronizeSide)
                {
                    var @event = ReplantedOnlineApi.EventManager.ZombieDieEvent.Handle(new(zombieNetworked, false));
                    if (@event.Cancel)
                    {
                        return false;
                    }

                    zombieNetworked.RpcDieLoot(false);
                }
                else
                {
                    if (!zombieNetworked.Dying)
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.DieNoLoot))]
    internal static void DieNoLootOriginal(this Zombie __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.DragUnder))]
    [HarmonyPrefix]
    private static bool Zombie_DragUnder_Prefix(Zombie __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide) return false;

            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked != null)
            {
                zombieNetworked.RpcDragUnder();
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.DragUnder))]
    internal static void DragUnderOriginal(this Zombie __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.MowDown))]
    [HarmonyPrefix]
    private static bool Zombie_MowDown_Prefix(Zombie __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (__instance.mZombieType.IsGravestoneOrTarget()) return false;

            if (!__instance.mDead)
            {
                var zombieNetworked = __instance.GetNetworked();
                if (zombieNetworked != null)
                {
                    if (VersusState.AmSynchronizeSide)
                    {
                        zombieNetworked.RpcMowDown();
                    }
                    else
                    {
                        if (!zombieNetworked.Dying)
                        {
                            return false;
                        }
                    }
                }
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.MowDown))]
    internal static void MowDownOriginal(this Zombie __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage))]
    [HarmonyPrefix]
    private static bool Zombie_TakeDamage_Prefix(Zombie __instance, int theDamage, DamageFlags theDamageFlags)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide) return false;

            if (__instance.mHasHead)
            {
                var zombieNetworked = __instance.GetNetworked();
                if (zombieNetworked != null)
                {
                    zombieNetworked.RpcTakeDamage(theDamage, theDamageFlags);
                }
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.TakeDamage))]
    internal static void TakeDamageOriginal(this Zombie __instance, int theDamage, DamageFlags theDamageFlags)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.HitIceTrap))]
    [HarmonyPrefix]
    private static bool Zombie_HitIceTrap_Prefix(Zombie __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide) return false;

            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked != null)
            {
                // Execute the original RemoveIceTrap first to get timers
                __instance.HitIceTrapOriginal();
                if (__instance.mIceTrapCounter > 0)
                {
                    zombieNetworked.RpcSetFrozen(true);
                }
            }

            return false;
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.HitIceTrap))]
    internal static void HitIceTrapOriginal(this Zombie __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.RemoveIceTrap))]
    [HarmonyPrefix]
    private static bool Zombie_RemoveIceTrap_Prefix(Zombie __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide)
                return false;

            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked != null)
            {
                // Execute the original RemoveIceTrap first to get timers
                __instance.RemoveIceTrapOriginal();
                if (__instance.mChilledCounter > 0)
                {
                    zombieNetworked.RpcSetFrozen(false);
                }
            }

            return false;
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.RemoveIceTrap))]
    internal static void RemoveIceTrapOriginal(this Zombie __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.ApplyBurn))]
    [HarmonyPrefix]
    private static bool Zombie_ApplyBurn_Prefix(Zombie __instance)
    {
        // Only handle network synchronization if we're in a multiplayer lobby
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide)
                return false;

            if (__instance.mZombieType.IsGravestoneOrTarget())
                return false;

            bool reallyDead = __instance.mBodyHealth <= 1800;
            if (reallyDead)
            {
                if (__instance.mBoard.mPlantRow[__instance.mRow] == PlantRowType.Pool)
                {
                    __instance.DieNoLoot();
                    return false;
                }
            }

            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked != null)
            {
                zombieNetworked.RpcApplyBurn();
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.ApplyBurn))]
    internal static void ApplyBurnOriginal(this Zombie __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.StartMindControlled))]
    [HarmonyPrefix]
    private static bool Zombie_StartMindControlled_Prefix(Zombie __instance)
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (!VersusState.AmSynchronizeSide) return false;

            var zombieNetworked = __instance.GetNetworked();
            if (zombieNetworked != null)
            {
                zombieNetworked.RpcMindControlled();
            }
        }

        return true;
    }

    [HarmonyReversePatch]
    [HarmonyPatch(typeof(Zombie), nameof(Zombie.StartMindControlled))]
    internal static void StartMindControlledOriginal(this Zombie __instance)
    {
        throw new NotImplementedException("Reverse Patch Stub");
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.UpdateYuckyFace))]
    [HarmonyPrefix]
    private static void Zombie_UpdateYuckyFace_Prefix(Zombie __instance, ref (int Row, int RenderOrder) __state)
    {
        __state = (__instance.mRow, __instance.RenderOrder);
    }

    [HarmonyPatch(typeof(Zombie), nameof(Zombie.UpdateYuckyFace))]
    [HarmonyPostfix]
    private static void Zombie_UpdateYuckyFace_Postfix(Zombie __instance, (int Row, int RenderOrder) __state)
    {
        if (ReplantedLobby.AmInLobby())
        {
            if (VersusState.AmSynchronizeSide)
            {
                if (__instance.mRow != __state.Row)
                {
                    var zombieNetworked = __instance.GetNetworked();
                    if (zombieNetworked != null)
                    {
                        zombieNetworked.RpcMoveToRow(__instance.mRow);
                    }
                }
            }
            else
            {
                __instance.mRow = __state.Row;
                __instance.RenderOrder = __state.RenderOrder;
            }
        }
    }
}