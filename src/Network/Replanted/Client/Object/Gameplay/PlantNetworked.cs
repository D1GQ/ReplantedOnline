using Il2CppInterop.Runtime.Attributes;
using Il2CppReloaded.Gameplay;
using MelonLoader;
using ReplantedOnline.Api;
using ReplantedOnline.Attributes.Network;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Modules.Modded;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.MonoScripts.Network;
using ReplantedOnline.MonoScripts.Unity;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay.PlantComponents;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Patches.Replanted.Gameplay.Versus.Sync;
using ReplantedOnline.Structs.Network;
using ReplantedOnline.Structs.Replanted;
using ReplantedOnline.Utilities.Modded;
using ReplantedOnline.Utilities.Unity;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay;

/// <summary>
/// Represents a networked plant on the board, handling synchronization of plant state
/// </summary>
[RegisterTypeInIl2Cpp]
public sealed class PlantNetworked : NetworkObject
{
    /// <summary>
    /// Gets the current target zombie.
    /// </summary>
    [HideFromIl2Cpp]
    public Zombie? Target { get; set; }

    internal readonly LazyReference<Plant> _p = new();

    /// <summary>
    /// The underlying plant instance that this networked object represents.
    /// </summary>
    public Plant? Plant => _p.Value;

    /// <summary>
    /// The type of seed used to plant this plant when spawning.
    /// </summary>
    public SeedType SeedType;

    /// <summary>
    /// The spawn type of the plant.
    /// </summary>
    public SpawnType SpawnType;

    /// <summary>
    /// The grid X coordinate where this plant is located when spawning.
    /// </summary>
    public BoardUnitX BoardUnitX;

    /// <summary>
    /// The grid Y coordinate where this plant is located when spawning.
    /// </summary>
    public BoardUnitY BoardUnitY;

    /// <summary>
    /// Gets if the the plant is currently dying on the network.
    /// </summary>
    public bool Dying { get; internal set; }

    /// <summary>
    /// The network component responsible for the plant's logic and state synchronization.
    /// </summary>
    public PlantNetworkComponent LogicComponent = default!;

    /// <inheritdoc/>
    public sealed override string GetObjectName()
    {
        return $"{Enum.GetName(Plant!.mSeedType)}Plant ({NetworkId})";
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
        LogicComponent = (PlantNetworkComponent)RegisterNetworkComponent.TryCreateInstance(SeedType, typeof(PlantNetworkComponent))!;
        AddNetworkComponent(LogicComponent);
        var plant = Plant;
        if (plant != null)
        {
            plant.AddNetworkedLookup(this);

            if (plant.mSubclass == PlantSubClass.Shooter)
            {
                if (ReplantedLobby.LobbyData.TryGet(out var lobbyData) && lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
                {
                    plant.mLaunchRate += versusModeConfig.PlantShooterLaunchRateSurplus;
                }
            }
        }

        if (SpawnType == SpawnType.ChinaJalapeno)
        {
            LogicComponent = AddNewNetworkComponent<ChinaJalapenoNetworkComponent>();
        }

        ReplantedOnlineApi.EventManager.PlantSpawnedEvent.Handle(new(this));
    }

    private bool _waitingToDespawn;

    /// <summary>
    /// Begins waiting for the plant to die or become null, then despawns and destroys the networked object.
    /// </summary>
    /// <param name="waitToBeReady">Whether to wait until the object is ready to despawn before destroying it.</param>
    public void DespawnAndDestroyWhenDeadOrNull(bool waitToBeReady = false)
    {
        if (!_waitingToDespawn)
        {
            _waitingToDespawn = true;
            this.StartCoroutine(CoroutineUtils.WaitForCondition(() => Plant == null || Plant.mDead, () =>
            {
                DespawnAndDestroy(waitToBeReady);
            }));
        }
    }

    /// <inheritdoc/>
    public sealed override void OnRejected()
    {
        var plant = Plant;
        if (plant == null)
            return;

        if (!plant.mDead)
        {
            plant.DieOriginal();
        }
    }

    /// <inheritdoc/>
    public sealed override void OnDestroyed()
    {
        this.RemoveNetworkedLookup();

        var plant = Plant;
        if (plant == null)
            return;

        if (!Dying)
        {
            plant.DieOriginal();
        }
    }

    private void Update()
    {
        if (!IsOnNetwork)
            return;

        LogicComponent.Update();
    }

    /// <summary>
    /// Kills the plant across the network.
    /// </summary>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcDie(MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (Dying)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        Dying = true;

        if (rpcInfo.IsLocal)
        {
            DespawnAndDestroy(true);
        }
        else
        {
            Plant?.DieOriginal();
            IsReadyToDespawn = true;
        }
    }

    /// <summary>
    /// Notifies clients that the plant has been shoveled.
    /// </summary>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.After)]
    public void RpcShoveled(MethodRpc.RpcInfo rpcInfo = default!)
    {
        var @event = ReplantedOnlineApi.EventManager.PlantShoveledEvent.Handle(new(this));
        if (@event.Cancel)
        {
            if (rpcInfo.IsLocal)
            {
                rpcInfo.Local.CancelSend = true;
            }

            return;
        }

        if (Dying)
        {
            return;
        }

        Dying = true;
        Plant!.mBoard.mPlantsShoveled++;
        Plant?.DieOriginal();
        Instances.GameplayActivity.PlaySample(Il2CppReloaded.Constants.Sound.SOUND_PLANT2);

        if (rpcInfo.IsLocal)
        {
            DespawnAndDestroy(true);
        }
        else
        {
            IsReadyToDespawn = true;
        }
    }

    /// <summary>
    /// Squashes the plant across the network.
    /// </summary>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public void RpcSquashPlant(MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (Dying)
        {
            rpcInfo.Local.CancelSend = true;
            return;
        }

        Dying = true;

        if (rpcInfo.IsLocal)
        {
            DespawnAndDestroyWhenDeadOrNull(true);
        }
        else
        {
            Plant?.SquishOriginal();
            IsReadyToDespawn = true;
        }
    }

    /// <summary>
    /// Handles the plant being ready to fire across the network.
    /// </summary>
    /// <param name="row">The row the plant is firing in.</param>
    /// <param name="plantWeapon">The weapon being fired.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    /// <returns>The weapon that was fired.</returns>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public PlantWeapon RpcReadyToFire(PackedInt row, PlantWeapon plantWeapon, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (LogicComponent is KernelpultNetworkComponent component)
        {
            if (rpcInfo.IsLocal)
            {
                component.RandomizeWeapon();
                plantWeapon = component.GetWeapon();
                rpcInfo.Local.Args[1] = plantWeapon;
                return plantWeapon;
            }

            component.SetVisuals(plantWeapon);
        }
        else if (rpcInfo.IsLocal)
        {
            return plantWeapon;
        }

        // Play animation
        Plant?.FindTargetAndFireOriginal(row, plantWeapon);
        return plantWeapon;
    }

    /// <summary>
    /// Fires the plant across the network at the given target.
    /// </summary>
    /// <param name="target">The zombie being targeted.</param>
    /// <param name="row">The row the plant is firing in.</param>
    /// <param name="plantWeapon">The weapon being fired.</param>
    /// <param name="rpcInfo">The RPC metadata supplied by the network method dispatcher.</param>
    /// <returns>The weapon that was fired.</returns>
    [HideFromIl2Cpp]
    [MethodRpc(LocalExecution.Before)]
    public PlantWeapon RpcFire(Zombie target, PackedInt row, PlantWeapon plantWeapon, MethodRpc.RpcInfo rpcInfo = default!)
    {
        if (LogicComponent is KernelpultNetworkComponent component)
        {
            if (rpcInfo.IsLocal)
            {
                component.SetVisuals(PlantWeapon.Primary);
                plantWeapon = component.GetWeapon();
                rpcInfo.Local.Args[2] = plantWeapon;
                return plantWeapon;
            }

            component.SetVisuals(PlantWeapon.Primary);
        }
        else if (rpcInfo.IsLocal)
        {
            return plantWeapon;
        }

        Plant?.FireOriginal(target, row, plantWeapon);
        return plantWeapon;
    }

    /// <summary>
    /// Sets the plant's target zombie across the network.
    /// </summary>
    /// <param name="target">The zombie to target.</param>
    [MethodRpc(LocalExecution.None)]
    public void RpcSetZombieTarget(Zombie target)
    {
        Target = target;
    }

    /// <summary>
    /// Upgrades the plant to the given seed type across the network.
    /// </summary>
    /// <param name="upgrade">The seed type to upgrade to.</param>
    [MethodRpc(LocalExecution.Before)]
    public void RpcUpgrade(SeedType upgrade)
    {
        if (Plant == null)
            return;

        if (!Plant.IsUpgradableTo(upgrade))
            return;

        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        if (!lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
            return;

        if (versusModeConfig.GetPlantConfig(upgrade) == null)
            return;

        bool wasOnNetwork = IsOnNetwork;
        IsOnNetwork = false;

        var plant = Plant;
        plant.mController.Die();
        SeedType = upgrade;
        plant.PlantInitialize(BoardUnitX, BoardUnitY, upgrade, SeedType.None);
        plant.mBoard.DoPlantingEffects(BoardUnitX, BoardUnitY, plant);

        _p.SetTarget(() => plant.mController.m_plant);
        IsOnNetwork = wasOnNetwork;
        gameObject.name = GetObjectName();
    }

    /// <inheritdoc/>
    [HideFromIl2Cpp]
    public sealed override void Serialize(PacketWriter packetWriter, bool init)
    {
        if (init)
        {
            // Set spawn info
            packetWriter.WriteEnum(SeedType);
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
            SeedType = packetReader.ReadEnum<SeedType>();
            SpawnType = packetReader.ReadEnum<SpawnType>();
            BoardUnitX = packetReader.ReadBoardUnitX();
            BoardUnitY = packetReader.ReadBoardUnitY();

            var plant = SeedPacketDefinitions.SpawnPlant(SeedType, BoardUnitX, BoardUnitY, false).Plant;
            _p.SetTarget(() => plant?.mController?.m_plant);

            OnInit();

            LogicComponent.Deserialize(packetReader, init);

            return;
        }

        LogicComponent.Deserialize(packetReader, init);
    }
}