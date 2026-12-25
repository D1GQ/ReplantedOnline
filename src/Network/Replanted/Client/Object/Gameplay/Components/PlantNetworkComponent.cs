using Il2CppReloaded.Gameplay;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Modules.Unity;
using ReplantedOnline.Network.Replanted.Client.Object.Component;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Utilities.Modded;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;

/// <inheritdoc/>
public class PlantNetworkComponent : NetworkComponent
{
    /// <summary>
    /// Gets the NetworkObject that owns this component.
    /// </summary>
    protected PlantNetworked Net { get; private set; } = default!;

    /// <inheritdoc/>
    public sealed override void Init()
    {
        Net = (NetObj as PlantNetworked)!;
        var plant = Net.Plant;
        if (plant != null)
        {
            OnInit(plant);
        }
    }

    /// <summary>
    /// Called during <see cref="Init"/> once the owning plant has been resolved.
    /// Override to perform component-specific initialization.
    /// </summary>
    /// <param name="plant">The plant owned by this component's network object.</param>
    public virtual void OnInit(Plant plant) { }

    /// <summary>
    /// Called when the owning plant dies. Override to handle component-specific death behavior.
    /// </summary>
    /// <param name="plant">The plant that died, or <c>null</c> if unavailable.</param>
    /// <param name="deathReason">The reason the plant died.</param>
    public virtual void OnDeath(Plant? plant, DeathReason deathReason) { }

    /// <inheritdoc/>
    public sealed override void Update()
    {
        var plant = Net.Plant;
        if (plant == null)
            return;

        OnUpdate(plant);
    }

    /// <summary>
    /// Called during <see cref="Update"/> once the owning plant has been resolved.
    /// The default implementation synchronizes plant health.
    /// Override to add component-specific per-frame logic.
    /// </summary>
    /// <param name="plant">The plant owned by this component's network object.</param>
    public virtual void OnUpdate(Plant plant)
    {
        UpdateHealthSync(plant);
    }

    /// <summary>
    /// The last synchronized plant health value, or <c>null</c> if none has been received.
    /// </summary>
    public int? LastSyncPlantHealth;

    private readonly UnityTimer _dirtyHpTimer = new();

    /// <summary>
    /// Synchronizes the plant's health across the network. On the owning client, periodically
    /// marks the component dirty when health changes. On non-owning clients, applies the last
    /// synced health value (clamped to a minimum of 25).
    /// </summary>
    /// <param name="plant">The plant whose health should be synchronized.</param>
    protected void UpdateHealthSync(Plant plant)
    {
        if (Net.AmOwner)
        {
            if (!Net.Dying && !plant.mDead)
            {
                if (_dirtyHpTimer.AccumulatedTime > 1f && LastSyncPlantHealth != plant.mPlantHealth)
                {
                    _dirtyHpTimer.Reset();
                    Net.MarkDirty();
                    LastSyncPlantHealth = plant.mPlantHealth;
                }
            }
        }
        else
        {
            if (!Net.Dying && !plant.mDead)
            {
                if (LastSyncPlantHealth != null)
                {
                    plant.mPlantHealth = LastSyncPlantHealth.Value;
                }

                if (plant.mPlantHealth < 25)
                {
                    plant.mPlantHealth = 25;
                }
            }
        }
    }

    /// <inheritdoc/>
    public override void Serialize(PacketWriter packetWriter, bool init)
    {
        var plant = Net.Plant;
        packetWriter.WriteBool(Net.Plant == null);

        if (init)
        {
            if (plant != null)
            {
                plant.mController.SerializeCharacterSkin(packetWriter);
            }
        }

        if (plant != null)
        {
            packetWriter.WritePackedInt(plant.mPlantHealth);
        }
    }

    /// <inheritdoc/>
    public override void Deserialize(PacketReader packetReader, bool init)
    {
        var plant = Net.Plant;
        bool isPlantNull = packetReader.ReadBool();

        if (init)
        {
            if (!isPlantNull && plant != null)
            {
                plant.mController.DeserializeCharacterSkin(packetReader);
            }
        }

        if (!isPlantNull && plant != null)
        {
            LastSyncPlantHealth = Math.Max(packetReader.ReadPackedInt(), 25);
        }
    }
}