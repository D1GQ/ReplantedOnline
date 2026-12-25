using Il2CppInterop.Runtime.Attributes;
using Il2CppReloaded.Gameplay;
using MelonLoader;
using ReplantedOnline.Api;
using ReplantedOnline.Attributes.Network;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.MonoScripts.Network;
using ReplantedOnline.MonoScripts.Unity;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.ZombieComponents;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Patches.Replanted.Gameplay.Versus.Sync;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Structs.Replanted;
using ReplantedOnline.Utilities.Modded;
using ReplantedOnline.Utilities.Unity;
using UnityEngine;
using Zombie = Il2CppReloaded.Gameplay.Zombie;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay;

/// <summary>
/// Represents a networked zombie on the board, handling synchronization of zombie state
/// </summary>
[RegisterTypeInIl2Cpp]
public sealed class ZombieNetworked : NetworkObject
{
    /// <summary>
    /// Gets the current target zombie.
    /// </summary>
    [HideFromIl2Cpp]
    public Plant? Target { get; set; }

    internal readonly LazyReference<Zombie> _z = new();

    /// <summary>
    /// The underlying zombie instance that this networked object represents.
    /// </summary>
    public Zombie? Zombie => _z.Value;

    /// <summary>
    /// The type of zombie this networked object represents when spawning.
    /// </summary>
    public ZombieType ZombieType;

    /// <summary>
    /// The spawn type of the zombie.
    /// </summary>
    public SpawnType SpawnType;

    /// <summary>
    /// The grid X coordinate where this zombie is located when spawning.
    /// </summary>
    public BoardUnitX BoardUnitX;

    /// <summary>
    /// The grid Y coordinate where this zombie is located when spawning.
    /// </summary>
    public BoardUnitY BoardUnitY;

    /// <summary>
    /// The current event state the zombie is in.
    /// </summary>
    public EventState Event;

    /// <summary>
    /// Gets if the the zombie is currently dying on the network.
    /// </summary>
    public bool Dying { get; internal set; }

    /// <summary>
    /// The network component handling the zombie's custom pool logic.
    /// </summary>
    public ZombieCustomPoolLogicNetworkComponent PoolComponent = default!;

    /// <summary>
    /// The network component responsible for the zombie's logic and state synchronization.
    /// </summary>
    public ZombieNetworkComponent LogicComponent = default!;

    /// <summary>
    /// Whether the zombie is currently entering the house.
    /// </summary>
    public bool EnteringHouse;

    /// <inheritdoc/>
    public sealed override string GetObjectName()
    {
        return $"{Enum.GetName(Zombie!.mZombieType)}Zombie ({NetworkId})";
    }

    /// <inheritdoc/>
    [HideFromIl2Cpp]
    protected sealed override void OnClone(RuntimePrefab prefab)
    {
        var networkedDebugger = gameObject.AddComponent<NetworkedDebugger>();
        networkedDebugger.Initialize(this);
    }

    /// <inheritdoc/>
    public sealed override void OnInit()
    {
        LogicComponent = (ZombieNetworkComponent)RegisterNetworkComponent.TryCreateInstance(ZombieType, typeof(ZombieNetworkComponent))!;
        AddNetworkComponent(LogicComponent);

        PoolComponent = AddNewNetworkComponent<ZombieCustomPoolLogicNetworkComponent>();

        if (SpawnType is SpawnType.BungeeDropZombie or SpawnType.BungeeDropZombieNoTarget)
        {
            LogicComponent = AddNewNetworkComponent<BungeeDropZombieComponent>();
        }

        Zombie?.AddNetworkedLookup(this);

        ReplantedOnlineApi.EventManager.ZombieSpawnedEvent.Handle(new(this));
    }

    private bool _waitingToDespawn;

    /// <summary>
    /// Begins waiting for the zombie to die or become null, then despawns and destroys the networked object.
    /// </summary>
    /// <param name="waitToBeReady">Whether to wait until the object is ready to despawn before destroying it.</param>
    public void DespawnAndDestroyWhenNullOrDead(bool waitToBeReady = false)
    {
        if (!_waitingToDespawn)
        {
            _waitingToDespawn = true;
            this.StartCoroutine(CoroutineUtils.WaitForCondition(() => Zombie == null || Zombie.mDead, () =>
            {
                DespawnAndDestroy(waitToBeReady);
            }));
        }
    }

    /// <inheritdoc/>
    public sealed override void OnRejected()
    {
        var zombie = Zombie;
        if (zombie == null)
            return;

        if (!zombie.mDead)
        {
            zombie.DieNoLootOriginal();
        }
    }

    /// <inheritdoc/>
    public sealed override void OnDestroyed()
    {
        this.RemoveNetworkedLookup();

        var zombie = Zombie;
        if (zombie == null)
            return;

        if (!Dying)
        {
            zombie.DieNoLootOriginal();
        }
    }

    private void Update()
    {
        if (!IsOnNetwork)
            return;

        PoolComponent.Update();
        LogicComponent.Update();
    }

    /// <summary>
    /// Applies damage to the zombie across the network.
    /// </summary>
    /// <param name="theDamage">The amount of damage to apply.</param>
    /// <param name="theDamageFlags">Flags describing the type of damage.</param>
    [MethodRpc(LocalExecution.None)]
    public void RpcTakeDamage(PackedInt theDamage, DamageFlags theDamageFlags)
    {
        if (Zombie == null)
            return;

        int minimumHealth = 5;
        int relevantHealth;

        if (((theDamageFlags & DamageFlags.Spike) == DamageFlags.Spike ||
            (theDamageFlags & DamageFlags.BypassesShield) == DamageFlags.BypassesShield) &&
            ZombieType != ZombieType.Target)
        {
            relevantHealth = Zombie.mBodyHealth + Zombie.mHelmHealth;
        }
        else
        {
            relevantHealth = Zombie.mBodyHealth + Zombie.mHelmHealth + Zombie.mShieldHealth;
        }

        if (theDamage >= relevantHealth - (minimumHealth - 1))
        {
            int damageToApply = relevantHealth - minimumHealth;

            if (damageToApply > 0)
            {
                Zombie.TakeDamageOriginal(damageToApply, theDamageFlags);
            }
        }
        else
        {
            Zombie.TakeDamageOriginal(theDamage, theDamageFlags);
        }
    }

    /// <summary>
    /// Kills the zombie across the network with a normal death.
    /// </summary>
    /// <param name="damageFlags">The damage flags associated with the death.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcDeath(DamageFlags damageFlags, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (Dying)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        Dying = true;

        LogicComponent.OnDeath(Zombie, DeathReason.Normal);

        if (rpcInfo.IsLocal)
        {
            DespawnAndDestroyWhenNullOrDead(true);
        }
        else
        {
            Zombie?.PlayDeathAnimOriginal(damageFlags);
            IsReadyToDespawn = true;
        }
    }

    /// <summary>
    /// Kills the zombie across the network.
    /// </summary>
    /// <param name="withLoot">Whether the zombie should die with loot.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcDieLoot(bool withLoot, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (Dying)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        Dying = true;

        LogicComponent.OnDeath(Zombie, DeathReason.Normal);

        if (rpcInfo.IsLocal)
        {
            DespawnAndDestroy(true);
        }
        else
        {
            if (withLoot)
            {
                Zombie?.DieWithLootOriginal();
            }
            else
            {
                Zombie?.DieNoLootOriginal();
            }
            IsReadyToDespawn = true;
        }
    }

    /// <summary>
    /// Drags the zombie under across the network.
    /// </summary>
    [MethodRpc(LocalExecution.None)]
    public void RpcDragUnder()
    {
        Zombie?.DragUnderOriginal();
    }

    /// <summary>
    /// Mows down the zombie across the network.
    /// </summary>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcMowDown(MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (Dying)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        Dying = true;

        LogicComponent.OnDeath(Zombie, DeathReason.Normal);

        if (rpcInfo.IsLocal)
        {
            DespawnAndDestroy(true);
        }
        else
        {
            Zombie?.MowDownOriginal();
            IsReadyToDespawn = true;
        }
    }

    /// <summary>
    /// Sets the zombie's plant target across the network.
    /// </summary>
    /// <param name="target">The plant to target.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcSetPlantTarget(Plant target, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (rpcInfo.IsLocal && Target == target)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        Target = target;
    }

    /// <summary>
    /// Notifies clients that the zombie is entering the house.
    /// </summary>
    /// <param name="xPos">The X position of the zombie when it entered the house.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcEnteringHouse(float xPos, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (EnteringHouse)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        EnteringHouse = true;

        VersusGameplayManager.EndGame(Zombie?.mController?.transform.position ?? Vector3.zero, PlayerTeam.Zombies);
        if (Zombie != null)
        {
            Zombie.mPosX = xPos;
            Zombie.mBoard.mCutScene.StartZombiesWon();
        }
    }

    /// <summary>
    /// Marks the zombie as mind-controlled across the network.
    /// </summary>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcMindControlled(MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (State is ReplantedOnlineMod.Constants.Network.ObjectStates.ZOMBIE_MIND_CONTROLLED_STATE)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        State = ReplantedOnlineMod.Constants.Network.ObjectStates.ZOMBIE_MIND_CONTROLLED_STATE;

        if (rpcInfo.IsLocal)
        {
            DespawnAndDestroyWhenNullOrDead();
        }
        else
        {
            Zombie?.StartMindControlledOriginal();
        }
    }

    /// <summary>
    /// Applies or removes the frozen/chilled state of the zombie across the network.
    /// </summary>
    /// <param name="hitIceTrap">Whether the zombie was hit by an ice trap.</param>
    /// <param name="counter">The counter value to apply on remote clients.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcSetFrozen(bool hitIceTrap, PackedInt counter = default, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (rpcInfo.IsLocal)
        {
            if (Zombie == null)
            {
                rpcInfo.Local.Args[1] = (PackedInt)0;
            }
            else if (hitIceTrap)
            {
                rpcInfo.Local.Args[1] = (PackedInt)Zombie.mIceTrapCounter;
            }
            else
            {
                rpcInfo.Local.Args[1] = (PackedInt)Zombie.mChilledCounter;
            }
        }
        else
        {
            if (Zombie == null)
                return;

            if (hitIceTrap)
            {
                Zombie.HitIceTrapOriginal();
                Zombie.mIceTrapCounter = counter;
            }
            else
            {
                Zombie.RemoveIceTrapOriginal();
                Zombie.mChilledCounter = counter;
            }
        }
    }

    /// <summary>
    /// Applies burn damage to the zombie across the network.
    /// </summary>
    /// <param name="reallyDead">Whether the burn is fatal on remote clients.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcApplyBurn(bool reallyDead = default, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (Zombie == null)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        if (Zombie.mZombieType.IsGravestoneOrTarget())
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        if (Dying)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        if (rpcInfo.IsLocal)
        {
            reallyDead = Zombie.mBodyHealth <= 1800;
            rpcInfo.Local.Args[0] = reallyDead;
            if (reallyDead)
            {
                Dying = true;
                LogicComponent.OnDeath(Zombie, DeathReason.Burned);
                DespawnAndDestroy(true);
            }
        }
        else
        {
            if (reallyDead)
            {
                Dying = true;
                LogicComponent.OnDeath(Zombie, DeathReason.Burned);
                Zombie?.ApplyBurnOriginal();
                IsReadyToDespawn = true;
            }
        }
    }

    /// <summary>
    /// Snaps the zombie to the given X position.
    /// </summary>
    /// <param name="posX">The X position to snap to.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(false, LocalExecution.None)]
    public void RpcSnapToPos(float posX, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (rpcInfo.Sender?.Team != PlayerTeam.Zombies)
        {
            return;
        }

        Zombie?.mPosX = posX;
    }

    /// <summary>
    /// Sets the zombie's network state to the given value, or clears it if the null state is given.
    /// </summary>
    /// <param name="state">The state to set.</param>
    [MethodRpc(LocalExecution.None)]
    public void RpcSetState(string state)
    {
        if (state == ReplantedOnlineMod.Constants.Network.ObjectStates.NULL_STATE)
        {
            State = null;
            return;
        }

        State = state;
    }

    /// <summary>
    /// Moves the zombie to the given row across the network.
    /// </summary>
    /// <param name="row">The row to move the zombie to.</param>
    [MethodRpc(LocalExecution.None)]
    public void RpcMoveToRow(PackedInt row)
    {
        if (Zombie == null)
            return;

        Zombie.mRow = row;
        Zombie.mRenderOrder = Board.MakeRenderOrder(RenderLayer.Zombie, row, 4);
        PoolComponent.WhiteWaterEffect?.UpdateSortingOrder(Zombie.mController);
    }

    /// <inheritdoc/>
    [HideFromIl2Cpp]
    public sealed override void Serialize(PacketWriter packetWriter, bool init)
    {
        if (init)
        {
            // Set spawn info
            packetWriter.WriteEnum(ZombieType);
            packetWriter.WriteEnum(SpawnType);
            packetWriter.WriteBoardUnitX(BoardUnitX);
            packetWriter.WriteBoardUnitY(BoardUnitY);

            LogicComponent.Serialize(packetWriter, init);
            ClearDirtyBits();

            return;
        }

        LogicComponent.Serialize(packetWriter, init);
        ClearDirtyBits();
    }

    /// <inheritdoc/>
    [HideFromIl2Cpp]
    public sealed override void Deserialize(PacketReader packetReader, bool init)
    {
        if (init)
        {
            // Read spawn info
            ZombieType = packetReader.ReadEnum<ZombieType>();
            SpawnType = packetReader.ReadEnum<SpawnType>();
            BoardUnitX = packetReader.ReadBoardUnitX();
            BoardUnitY = packetReader.ReadBoardUnitY();

            var zombie = SeedPacketDefinitions.SpawnZombie(ZombieType, BoardUnitX, BoardUnitY, SpawnType, false).Zombie;
            _z.SetTarget(() => zombie?.mController?.m_zombie);

            OnInit();

            LogicComponent.Deserialize(packetReader, init);

            return;
        }

        LogicComponent.Deserialize(packetReader, init);
    }
}