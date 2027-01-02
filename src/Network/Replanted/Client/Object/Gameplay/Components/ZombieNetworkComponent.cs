using Il2CppReloaded.Gameplay;
using Il2CppSystem.Linq;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Modules.Unity;
using ReplantedOnline.Network.Replanted.Client.Object.Component;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Utilities.Modded;
using UnityEngine;

namespace ReplantedOnline.Network.Replanted.Client.Object.Gameplay.Components;

/// <inheritdoc/>
public class ZombieNetworkComponent : NetworkComponent
{
    /// <summary>
    /// Gets the NetworkObject that owns this component.
    /// </summary>
    protected ZombieNetworked Net { get; private set; } = default!;

    /// <inheritdoc/>
    public sealed override void Init()
    {
        Net = (NetObj as ZombieNetworked)!;
        var zombie = Net.Zombie;
        if (zombie != null)
        {
            OnInit(zombie);
        }
    }

    /// <summary>
    /// Called during <see cref="Init"/> once the owning zombie has been resolved.
    /// Override to perform component-specific initialization.
    /// </summary>
    /// <param name="zombie">The zombie owned by this component's network object.</param>
    public virtual void OnInit(Zombie zombie) { }

    private static readonly ZombieType[] NonGroaningZombies =
    [
        ZombieType.Gravestone,
        ZombieType.Target,
        ZombieType.Yeti
    ];

    /// <summary>
    /// Computes the speed multiplier applied to the zombie based on nearby dancers,
    /// pool state, and fog conditions.
    /// </summary>
    /// <param name="zombie">The zombie to evaluate.</param>
    /// <returns>The clamped speed multiplier (between 0.25 and 1.8).</returns>
    public float GetVelocityMultiplier(Zombie zombie)
    {
        float multiplier = 1f;

        foreach (var zom in zombie.mBoard.m_zombies.EnumerateItems())
        {
            // Do not add speed multiplier to related backup dancer or dancer.
            if (zombie.IsLeaderOrFollowerOf(zom))
                continue;

            float distance = Vector2.Distance(new(zombie.mPosX, zombie.mPosY), new(zom.mPosX, zom.mPosY));

            if (distance < 225)
            {
                if (zom.mZombieType == ZombieType.Dancer)
                {
                    multiplier += 0.08f * Mathf.Lerp(3.5f, 1f, distance / 255);
                }
                else if (zom.mZombieType == ZombieType.BackupDancer)
                {
                    multiplier += 0.025f * Mathf.Lerp(3.5f, 1f, distance / 255);
                }
            }
        }

        if (zombie.mZombieType is not (ZombieType.DolphinRider or ZombieType.Snorkel))
        {
            if (Net.PoolComponent.InPool)
            {
                multiplier *= 0.95f;
            }
        }

        if (VersusState.ArenaSynced == ArenaType.PoolNight)
        {
            var gridX = PvZRUtils.ReloadedObjectXToGridX(zombie.mX);
            if (gridX >= zombie.mBoard.LeftFogColumn() &&
                FogUtils.GetFogAt(zombie.mBoard, gridX, zombie.mRow + 1) > 100)
            {
                multiplier *= 0.95f;
            }
        }

        multiplier = Mathf.Clamp(multiplier, 0.25f, 1.8f);

        return multiplier;
    }

    private float _accumulatedDistance = 0f;
    private readonly object _distanceLock = new();
    private float _lastVelocity = -1f;
    internal float VelocityMultiplier { get; private set; } = 1f;
    private readonly UnityTimer _updateAnimationSpeedTimer = new();

    /// <summary>
    /// Adds the given distance to the accumulator. The accumulated distance is applied
    /// (scaled by the zombie's speed multiplier) on the next <see cref="Update"/>.
    /// </summary>
    /// <param name="distance">The distance to accumulate.</param>
    public void AddDistance(float distance)
    {
        lock (_distanceLock)
        {
            _accumulatedDistance += distance;
        }
    }

    /// <inheritdoc/>
    public sealed override void Update()
    {
        var zombie = Net.Zombie;
        if (zombie == null)
            return;

        if (NonGroaningZombies.Contains(zombie.mZombieType))
        {
            zombie.mGroanCounter = int.MaxValue;
        }

        OnUpdate(zombie);

        float distance;
        lock (_distanceLock)
        {
            distance = _accumulatedDistance;
            _accumulatedDistance = 0f;
        }

        UpdatePosition(zombie, distance);

        if (_updateAnimationSpeedTimer.AccumulatedTime > NetworkExtensions.WithDirtyTimeMultiplier(0.25f))
        {
            var _lastVelocityMultiplier = VelocityMultiplier;
            VelocityMultiplier = GetVelocityMultiplier(zombie);
            if (_lastVelocity != zombie.mVelX || _lastVelocityMultiplier != VelocityMultiplier)
            {
                _lastVelocity = zombie.mVelX;
                zombie.UpdateAnimSpeed();
            }

            _updateAnimationSpeedTimer.Reset();
        }
    }

    /// <summary>
    /// Called during <see cref="Update"/> once the owning zombie has been resolved.
    /// Override to add component-specific per-frame logic.
    /// </summary>
    /// <param name="zombie">The zombie owned by this component's network object.</param>
    public virtual void OnUpdate(Zombie zombie) { }

    /// <summary>
    /// Called when the owning zombie dies.
    /// Override to handle component-specific death behavior.
    /// </summary>
    /// <param name="zombie">The zombie that died, or <c>null</c> if unavailable.</param>
    /// <param name="deathReason">The reason the zombie died.</param>
    public virtual void OnDeath(Zombie? zombie, DeathReason deathReason) { }

    private readonly UnityTimer dirtyPosTimer = new();

    /// <summary>
    /// Gets or sets the network-synced X position of the zombie.
    /// When this client is not the owner, the zombie's position is interpolated toward this value.
    /// </summary>
    public float? SyncedPosX;

    /// <summary>
    /// Updates the zombie's X position based on the given distance. Handles both authoritative
    /// owner movement (with periodic network sync) and non-owner interpolation toward <see cref="SyncedPosX"/>.
    /// </summary>
    /// <param name="zombie">The zombie to update.</param>
    /// <param name="distance">The base distance to move.</param>
    /// <param name="useNonNetworkLogic">When <c>true</c>, applies the raw walking movement without network smoothing.</param>
    protected virtual void UpdatePosition(Zombie zombie, float distance, bool useNonNetworkLogic = false)
    {
        // Don't allow position updates during PushBack event
        if (Net.Event == EventState.PushBack)
        {
            return;
        }

        if (useNonNetworkLogic)
        {
            // Move the zombie based on walking direction
            if (!zombie.IsWalkingBackwards())
            {
                zombie.mPosX -= distance;
            }
            else
            {
                zombie.mPosX += distance;
            }

            return;
        }

        if (Net.AmOwner)
        {
            UpdatePosition(zombie, distance, true);

            // Sync position to network every 0.25 seconds, but only if position changed
            if (dirtyPosTimer.AccumulatedTime > NetworkExtensions.WithDirtyTimeMultiplier(0.25f) &&
                SyncedPosX != zombie.mPosX)
            {
                SyncedPosX = zombie.mPosX;
                dirtyPosTimer.Reset();
                Net.MarkDirty();
            }
        }
        else
        {
            if (SyncedPosX == null)
                return;

            // Calculate the difference between current and target positions
            float targetPos = SyncedPosX.Value;
            float currentPos = zombie.mPosX;
            float diff = targetPos - currentPos;

            if (Mathf.Abs(diff) < 0.001f)
            {
                zombie.mPosX = targetPos;
                SyncedPosX = null;
                return;
            }

            // Get absolute distance
            float diffAbs = Mathf.Abs(diff);

            // Chilled multiplier
            float chilledMultiplier = zombie.IsMovingAtChilledSpeed() ? 0.75f : 1f;

            // Speed multiplier
            float speedMultiplier = (0.8f + (diffAbs * 0.02f)) * chilledMultiplier;

            // Cap max speed
            speedMultiplier = Mathf.Min(speedMultiplier, 5f);

            // Calculate how much to move:
            float moveAmount = Mathf.Min(diffAbs, distance * speedMultiplier);

            // Determine direction to move
            float moveDirection = Mathf.Sign(diff);

            // Apply the movement
            zombie.mPosX += moveAmount * moveDirection;
        }
    }

    /// <summary>
    /// Smoothly interpolates the zombie's position toward the network-synced target.
    /// Does nothing on the owning client or when no synced position is available.
    /// </summary>
    public void InterpolatePosition()
    {
        if (Net.AmOwner)
            return;

        if (SyncedPosX == null)
            return;

        var zombie = Net.Zombie;
        if (zombie == null)
            return;

        UpdatePosition(zombie, 1f);
    }

    /// <inheritdoc/>
    public override void Serialize(PacketWriter packetWriter, bool init)
    {
        var zombie = Net.Zombie;
        packetWriter.WriteBool(zombie == null);

        if (init)
        {
            if (zombie != null)
            {
                zombie.mController.SerializeCharacterSkin(packetWriter);
            }
            return;
        }

        if (zombie != null)
        {
            packetWriter.WritePackedFloat(zombie.mVelX);
            packetWriter.WritePackedFloat(zombie.mPosX, 400f);
        }
    }

    /// <inheritdoc/>
    public override void Deserialize(PacketReader packetReader, bool init)
    {
        var zombie = Net.Zombie;
        bool isZombieNull = packetReader.ReadBool();

        if (init)
        {
            if (!isZombieNull && zombie != null)
            {
                zombie.mController.DeserializeCharacterSkin(packetReader);
            }
            return;
        }

        if (!isZombieNull && zombie != null)
        {
            zombie.mVelX = packetReader.ReadPackedFloat();
            SyncedPosX = packetReader.ReadPackedFloat(400f);
        }
    }
}