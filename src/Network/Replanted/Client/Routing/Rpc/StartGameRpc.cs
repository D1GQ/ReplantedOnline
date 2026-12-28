using Il2CppReloaded.Gameplay;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Network;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Interfaces.Network;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Modules.Replanted;
using ReplantedOnline.Modules.Replanted.Versus;
using ReplantedOnline.Modules.Replanted.Versus.Gamemodes;
using ReplantedOnline.MonoScripts.Modded;
using ReplantedOnline.Network.Replanted.Client.Routing.Packet;
using ReplantedOnline.Network.Replanted.Serialization;
using ReplantedOnline.Patches.Replanted.Gameplay.UI;
using ReplantedOnline.Utilities.MelonLoader;
using ReplantedOnline.Utilities.Modded;
using System.Collections;

namespace ReplantedOnline.Network.Replanted.Client.Routing.Rpc;

[RegisterRpc(RpcType.StartGame)]
internal sealed class StartGameRpc : IRpcMessage<VersusGamemodeType>
{
    /// <inheritdoc/>
    public void Send(VersusGamemodeType gamemode)
    {
        var packetWriter = PacketWriter.Get();
        packetWriter.WriteEnum(gamemode);
        if (gamemode == VersusGamemodeType.Random)
        {
            var zombieSeedTypes = RandomGamemode.PickZombieSeedPacketTypes();
            var plantSeedTypes = RandomGamemode.PickPlantSeedPacketTypes(zombieSeedTypes.AsReadOnly());
            packetWriter.WritePackedInt(zombieSeedTypes.Count);
            foreach (var zombieSeedType in zombieSeedTypes)
            {
                packetWriter.WriteEnum(zombieSeedType);
            }
            packetWriter.WritePackedInt(plantSeedTypes.Count);
            foreach (var plantSeedType in plantSeedTypes)
            {
                packetWriter.WriteEnum(plantSeedType);
            }
        }
        NetworkManager.Packet<RpcPacket>.Singleton.Send(RpcType.StartGame, packetWriter, true);
        packetWriter.Recycle();
        ReplantedLobby.LobbyData!.HasStarted.Value = true;
        ReplantedLobby.NetworkTransport!.Matchmaking.UpdateLobbyJoinable();
    }

    /// <inheritdoc/>
    public void Receive(ReplantedClientData sender, PacketReader packetReader)
    {
        // Only process StartGame RPCs from the actual lobby host
        if (sender.AmHost)
        {
            var gamemode = packetReader.ReadEnum<VersusGamemodeType>();
            if (gamemode == VersusGamemodeType.Random)
            {
                RandomGamemode.ChosenZombiesSeedTypes.Clear();
                RandomGamemode.ChosenPlantSeedTypes.Clear();
                int zombieSeedTypesCount = packetReader.ReadPackedInt();
                for (int i = 0; i < zombieSeedTypesCount; i++)
                {
                    SeedType zombieSeedType = packetReader.ReadEnum<SeedType>();
                    RandomGamemode.ChosenZombiesSeedTypes.Add(zombieSeedType);
                }
                int plantSeedTypesCount = packetReader.ReadPackedInt();
                for (int i = 0; i < plantSeedTypesCount; i++)
                {
                    SeedType plantSeedType = packetReader.ReadEnum<SeedType>();
                    RandomGamemode.ChosenPlantSeedTypes.Add(plantSeedType);
                }
            }

            ReplantedOnlineMod.Logger.Msg(typeof(StartGameRpc), "Game Starting...");

            CoroutineManager.Instance.StartCoroutine(CoStartGame(gamemode));
        }
        else
        {
            ReplantedOnlineMod.Logger.Warning(typeof(StartGameRpc), $"Rejected StartGame RPC from non-host: {sender.Name}");
        }
    }

    private static IEnumerator CoStartGame(VersusGamemodeType gamemode)
    {
        while (true)
        {
            if (ReplantedLobby.LobbyData == null)
            {
                yield break;
            }

            if (ReplantedLobby.LobbyData.HostTeam.Value != PlayerTeam.None)
            {
                break;
            }

            yield return null;
        }

        var arena = ReplantedLobby.LobbyData.ArenaType.Value;
        ReplantedLobby.LobbyData.CurrentArena = RegisterArena.TryCreateInstance(arena)!;
        SeedPacketDefinitions.UpdateDefinitionsFromConfigs(arena);
        ReplantedLobby.LobbyData.CurrentGamemode = RegisterVersusGamemode.TryCreateInstance(gamemode)!;
        ReplantedLobby.LobbyData.GamemodeType = gamemode;
        LevelEntries.SetupVersusArenaForGameplay(gamemode);
        ReplantedLobby.LobbyData!.CurrentGamemode.OnGameModeStart(Instances.GameplayActivity.VersusMode);
        VersusLobbyPatch.HideLobbyBackground();
        InputManager.SetListeningForNewDevice(false);
    }
}