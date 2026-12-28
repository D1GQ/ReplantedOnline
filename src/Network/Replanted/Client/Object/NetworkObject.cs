using Il2CppInterop.Runtime.Attributes;
using MelonLoader;
using ReplantedOnline.Interfaces;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Modules.Unity;
using ReplantedOnline.MonoScripts.Unity;
using ReplantedOnline.Network.Replanted.Client.Object.Component;
using ReplantedOnline.Network.Replanted.Client.Object.Gameplay;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Network.Replanted.Client.Routing.Packet;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Structs.Network;

namespace ReplantedOnline.Network.Replanted.Client.Object;

/// <summary>
/// Abstract Base class for all network-synchronized objects in ReplantedOnline.
/// Provides core functionality for ownership, synchronization, and remote procedure calls.
/// </summary>
[RegisterTypeInIl2Cpp]
public abstract class NetworkObject : RuntimePrefab, INetworkIdentifier, INetworkSerializable, ICatchedType
{
    /// <inheritdoc/>
    [HideFromIl2Cpp]
    public Type CatchedType
    {
        get
        {
            if (field == null)
            {
                field = GetType();
            }

            return field;
        }
    }

    /// <summary>
    /// Gets the parent network object associated with this instance.
    /// </summary>
    [HideFromIl2Cpp]
    public NetworkObject? ParentNetworkObject { get; private set; }

    /// <summary>
    /// if this NetworkObject is a child of another NetworkObject
    /// </summary>
    public bool AmChild { get; private set; }

    /// <summary>
    /// Contains the collection of child network objects associated with this instance.
    /// </summary>
    [HideFromIl2Cpp]
    public List<NetworkObject> ChildNetworkObjects { get; } = [];


    /// <summary>
    /// Contains the collection of network object components associated with this instance.
    /// </summary>
    [HideFromIl2Cpp]
    public List<NetworkComponent> NetworkComponents { get; } = [];

    /// <summary>
    /// Contains the lookups of network object components associated with this instance.
    /// </summary>
    private readonly Dictionary<Type, NetworkComponent> _networkComponentsLookup = [];

    /// <summary>
    /// Dictionary of registered network prefabs that can be spawned across the network.
    /// Key is the prefab ID, value is the NetworkObject prefab reference.
    /// </summary>
    public static readonly Dictionary<byte, NetworkObject> NetworkPrefabs = [];

    /// <summary>
    /// Dictionary of registered network prefabs that can be spawned across the network.
    /// Key is the prefab ID, value is the NetworkObject prefab reference.
    /// </summary>
    public static readonly Dictionary<Type, byte> PrefabIdTypeLookup = [];

    /// <summary>
    /// Constant value representing no prefab ID, used for dynamically created network objects.
    /// </summary>
    public const byte NO_PREFAB_ID = byte.MinValue;

    /// <summary>
    /// Gets or sets the synchronization bits tracker for this network object.
    /// Manages which properties need to be synchronized across the network.
    /// </summary>
    [HideFromIl2Cpp]
    public SyncedDirtyBits SyncedBits { get; set; } = new SyncedDirtyBits();

    /// <summary>
    /// Gets or sets the prefab identifier for this network object.
    /// Used to identify which prefab to instantiate for spawned objects.
    /// </summary>
    public byte PrefabId { get; set; } = NO_PREFAB_ID;

    /// <summary>
    /// Gets whether the local client is the owner of this network object.
    /// Determines if this client has authority to modify the object's state.
    /// </summary>
    public bool AmOwner => ReplantedLobby.NetworkTransport.Value?.LocalClientId == OwnerId;

    /// <summary>
    /// Gets or sets the Steam ID of the client who owns this network object.
    /// The owner has authority over the object's state and behavior.
    /// </summary>
    public ID OwnerId { get; set; } = ID.Null;

    /// <summary>
    /// Gets or sets whether this network object has been successfully spawned across the network.
    /// Indicates if the object is currently active and synchronized with other clients.
    /// </summary>
    public bool IsOnNetwork { get; set; }

    /// <summary>
    /// Gets or sets whether this network object is ready to despawn locally.
    /// </summary>
    public bool IsReadyToDespawn { get; set; }

    /// <summary>
    /// Gets or sets the unique network identifier for this object.
    /// Used to reference this specific object across all connected clients.
    /// </summary>
    public NetworkIdentifier NetworkId { get; set; } = NetworkIdentifier.Null;

    /// <summary>
    /// Gets or sets the dirty bits flag indicating modified properties.
    /// Each bit represents whether a specific property has changed since last sync.
    /// </summary>
    public uint DirtyBits { get; private set; }

    /// <summary>
    /// Gets whether any properties are dirty and need synchronization.
    /// Returns true if any bits in DirtyBits are set.
    /// </summary>
    public bool IsDirty => DirtyBits > 0U;

    /// <summary>
    /// Checks if a specific dirty bit is set at the given index.
    /// </summary>
    /// <param name="idx">The zero-based index of the bit to check.</param>
    /// <returns>True if the bit at the specified index is set.</returns>
    public bool IsDirtyBitSet(int idx)
    {
        return (DirtyBits & 1U << idx) > 0U;
    }

    /// <summary>
    /// Clears all dirty bits, marking all properties as synchronized.
    /// </summary>
    public void ClearDirtyBits()
    {
        DirtyBits = 0U;
    }

    /// <summary>
    /// Unsets a specific dirty bit at the given index.
    /// Marks a property as no longer needing synchronization.
    /// </summary>
    /// <param name="idx">The zero-based index of the bit to unset.</param>
    public void UnsetDirtyBit(int idx)
    {
        DirtyBits &= ~(1U << idx);

        if (!IsDirty && ReplantedLobby.LobbyData.TryGet(out var lobbyData))
        {
            lobbyData.DirtyNetworkObjects.Remove(this);
        }
    }

    /// <summary>
    /// Sets a specific dirty bit at the given index.
    /// Marks a property as modified and needing synchronization.
    /// </summary>
    /// <param name="idx">The zero-based index of the bit to set (0-31).</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when index is outside 0-31 range.</exception>
    public void SetDirtyBit(int idx)
    {
        if (idx < 0 || idx >= 32)
        {
            throw new ArgumentOutOfRangeException(nameof(idx), "Index must be between 0 and 31.");
        }

        DirtyBits |= 1U << idx;

        if (IsDirty && ReplantedLobby.LobbyData.TryGet(out var lobbyData))
        {
            lobbyData.DirtyNetworkObjects.Add(this);
        }
    }

    /// <summary>
    /// Marks the object as dirty by setting a default dirty bit.
    /// </summary>
    new public void MarkDirty()
    {
        SetDirtyBit(1);
    }

    /// <summary>
    /// Called when the network object is first initialized on the client side.
    /// </summary>
    public virtual void OnInit() { }

    /// <summary>
    /// Called after Network Object has been set active.
    /// </summary>
    public virtual void OnEnabled()
    {
        foreach (var component in NetworkComponents)
        {
            component.OnEnabled();
        }
    }

    /// <summary>
    /// Called when the network object has been rejected by host.
    /// </summary>
    public virtual void OnRejected() { }

    /// <summary>
    /// Called when the network object is being despawned/removed on the client side.
    /// </summary>
    public virtual void OnDespawn() { }

    /// <summary>
    /// Called when the network object is being destroyed.
    /// </summary>
    private void OnDestroy()
    {
        foreach (var component in NetworkComponents)
        {
            component.OnDestroyed();
        }
        OnDestroyed();
    }

    /// <summary>
    /// Called when the network object is being destroyed.
    /// </summary>
    public virtual void OnDestroyed() { }

    /// <summary>
    /// Gets the name to set the GameObject when the network object is spawned.
    /// </summary>
    /// <returns></returns>
    public virtual string GetObjectName()
    {
        return CatchedType.Name + $" ({NetworkId})";
    }

    /// <summary>
    /// Serializes the object's state for network transmission.
    /// Override this method to implement custom serialization logic.
    /// </summary>
    /// <param name="packetWriter">The packet writer to serialize data into.</param>
    /// <param name="init">Whether this is initial serialization or update serialization.</param>
    [HideFromIl2Cpp]
    public virtual void Serialize(PacketWriter packetWriter, bool init) { }

    /// <summary>
    /// Deserializes the object's state from network data.
    /// Override this method to implement custom deserialization logic.
    /// </summary>
    /// <param name="packetReader">The packet reader to deserialize data from.</param>
    /// <param name="init">Whether this is initial deserialization or update deserialization.</param>
    [HideFromIl2Cpp]
    public virtual void Deserialize(PacketReader packetReader, bool init) { }

    /// <summary>
    /// Adds a child NetworkObject to this instance's collection of child network objects.
    /// This operation is only permitted before the object has been spawned in the network.
    /// </summary>
    [HideFromIl2Cpp]
    public void AddChild(NetworkObject child)
    {
        if (IsOnNetwork)
            return;

        child.AmChild = true;
        child.ParentNetworkObject = this;
        ChildNetworkObjects.Add(child);
    }

    /// <summary>
    /// Adds a network component to this instance's collection of network components.
    /// </summary>
    [HideFromIl2Cpp]
    public void AddNetworkComponent(NetworkComponent networkComponent)
    {
        var type = networkComponent.CatchedType;
        if (_networkComponentsLookup.ContainsKey(type))
        {
            throw new Exception($"NetworkObject already contains a component with the type: {type.Name}");
        }

        networkComponent.NetObj = this;
        networkComponent.Index = NetworkComponents.Count;
        NetworkComponents.Add(networkComponent);
        _networkComponentsLookup[type] = networkComponent;
        networkComponent.Init();
    }

    /// <summary>
    /// Creates and adds a new network component to this instance's collection of network components.
    /// </summary>
    /// <typeparam name="T">The type of NetworkComponent to create and add.</typeparam>
    [HideFromIl2Cpp]
    public T AddNewNetworkComponent<T>() where T : NetworkComponent
    {
        var type = typeof(T);
        if (_networkComponentsLookup.ContainsKey(type))
        {
            throw new Exception($"NetworkObject already contains a component with the type: {type.Name}");
        }

        T component = (Activator.CreateInstance(typeof(T)) as T)!;
        AddNetworkComponent(component!);
        return component;
    }

    /// <summary>
    /// Gets network component from this instance's collection of network components by its type.
    /// </summary>
    /// <typeparam name="T">The type of  NetworkComponent to get.</typeparam>
    public T? GetNetworkComponent<T>() where T : NetworkComponent
    {
        var type = typeof(T);
        if (_networkComponentsLookup.TryGetValue(type, out var component))
        {
            return (component as T)!;
        }

        return null;
    }

    /// <summary>
    /// Trys to get network component from this instance's collection of network components by its type.
    /// </summary>
    /// <typeparam name="T">The type of  NetworkComponent to get.</typeparam>
    public bool TryGetNetworkComponent<T>(out T component) where T : NetworkComponent
    {
        component = GetNetworkComponent<T>()!;
        return component != null;
    }

    /// <summary>
    /// Spawns a new instance of a NetworkObject-derived type across the network.
    /// Creates the object locally and broadcasts spawn notification to all clients.
    /// </summary>
    /// <typeparam name="T">The type of NetworkObject to spawn, must derive from NetworkObject.</typeparam>
    /// <param name="callback">Optional callback to configure the object before spawning.</param>
    /// <param name="owner">The Steam ID of the owner who controls this network object.</param>
    /// <returns>The newly spawned NetworkObject instance.</returns>
    public static T? SpawnNew<T>(Action<T>? callback = null, ID owner = default) where T : NetworkObject
    {
        if (PrefabIdTypeLookup.TryGetValue(typeof(T), out var prefabId))
        {
            if (NetworkPrefabs.TryGetValue(prefabId, out var prefab))
            {
                T networkObj = prefab.Clone<T>();
                networkObj.transform.SetParent(GlobalGameObjects.NetworkObjectsGo.transform);
                callback?.Invoke(networkObj);
                networkObj.OnInit();
                NetworkManager.Packet<NetworkObjectSpawnPacket>.Singleton.Send(networkObj, owner);
                networkObj.gameObject.SetActive(true);
                networkObj.OnEnabled();
                return networkObj;
            }
        }

        return null;
    }

    /// <summary>
    /// Despawns the network object and removes it from all connected clients.
    /// Also destroys the associated game object.
    /// </summary>
    /// <param name="waitToBeReady">Indicate whether the network object should wait until locally want to despawn on the other side .</param>
    public void DespawnAndDestroy(bool waitToBeReady = false)
    {
        if (!AmOwner && !ReplantedLobby.AmLobbyHost() || AmChild)
            return;

        Despawn(waitToBeReady);
        Destroy(gameObject);
    }

    /// <summary>
    /// Despawns the network object and removes it from all connected clients.
    /// Cleans up network resources and sends despawn notification to other clients.
    /// </summary>
    /// <param name="waitToBeReady">Indicate whether the network object should wait until locally want to despawn on the other side .</param>
    public void Despawn(bool waitToBeReady = false)
    {
        if (!AmOwner && !ReplantedLobby.AmLobbyHost() || AmChild)
            return;

        if (IsOnNetwork)
        {
            NetworkManager.Packet<NetworkObjectDespawnPacket>.Singleton.Send(this, waitToBeReady);
        }
    }

    /// <summary>
    /// Initializes and registers network prefabs used for object spawning across the network.
    /// This method sets up predefined prefab templates that can be instantiated and synchronized
    /// between clients during multiplayer sessions.
    /// </summary>
    public static void InitializePrefabs()
    {
        CreateNetworkPrefab<PlantNetworked>(1);
        CreateNetworkPrefab<ZombieNetworked>(2);
    }

    /// <summary>
    /// Creates and registers a network prefab of the specified type with a unique identifier.
    /// The prefab is marked as hidden and persistent, serving as a template for network instantiation.
    /// </summary>
    private static T CreateNetworkPrefab<T>(byte prefabId, Action<T>? callback = null) where T : NetworkObject
    {
        var networkObject = CreatePrefab<T>($"{typeof(T)}:{prefabId}");
        networkObject.transform.SetParent(GlobalGameObjects.NetworkPrefabsObj.transform);
        callback?.Invoke(networkObject);
        networkObject.PrefabId = prefabId;
        NetworkPrefabs[prefabId] = networkObject;
        PrefabIdTypeLookup[typeof(T)] = prefabId;
        return networkObject;
    }

    /// <summary>
    /// Manages state tracking using bit flags.
    /// </summary>
    public sealed class SyncedDirtyBits
    {
        /// <summary>
        /// Gets or sets the current state of dirty bits as a bitmask.
        /// </summary>
        public uint DirtyBits { get; set; }

        /// <summary>
        /// Checks if a specific dirty bit is set at the given index.
        /// </summary>
        /// <param name="idx">The zero-based index of the bit to check.</param>
        /// <returns>True if the bit at the specified index is set, indicating the item is dirty.</returns>
        public bool IsDirtyBitSet(int idx)
        {
            return (DirtyBits & 1U << idx) > 0U;
        }
    }
}