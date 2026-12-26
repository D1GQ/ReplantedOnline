#if DEBUG
using Il2CppReloaded.Data;
using Il2CppReloaded.Gameplay;
using Il2CppReloaded.Services;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Interfaces.Versus;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Structs.Replanted;
using ReplantedOnline.Utilities.Modded;
using UnityEngine.InputSystem;

namespace ReplantedOnline.Modules.Replanted.Versus.Arenas;

[RegisterArena(ArenaType.Debug)]
internal sealed class DebugArena : IArena, IArenaData
{
    private enum DebugModes
    {
        Default,
        Gargantuar,
        Yeti,
        Pogo,
        Catapult,
        Bobsled,
        Polevaulter,
        Ladder,
        Bungee,
        Dancers,
        Flag,
        Garlic,
        Test
    }

    private DebugModes Mode = DebugModes.Default;

    /// <inheritdoc/>
    public MusicTune Music => MusicTune.None;

    /// <inheritdoc/>
    public SpawnType DefaultZombieSpawnType => SpawnType.RiseFromGround;

    /// <inheritdoc/>
    public QuickplaySeedTypes QuickPlayPlants => QuickplaySeedTypes.DefaultPlantQuickplaySeedTypes;

    /// <inheritdoc/>
    public QuickplaySeedTypes QuickPlayZombies => QuickplaySeedTypes.DefaultZombieQuickplaySeedTypes;

    /// <inheritdoc/>
    public LevelEntryData GetLevelEntryData()
    {
        return LevelEntries.GetLevel("Level-Minigame-Beghouled")!;
    }

    /// <inheritdoc/>
    public void SetupVersusLevel(LevelEntryData versusLevelData)
    {
        versusLevelData.m_gameArea = GameArea.Day;
        versusLevelData.m_backgroundPrefab = GetLevelEntryData().m_backgroundPrefab;
    }

    /// <inheritdoc/>
    public CustomRecommentedFlags GetRecommentedFlags(SeedType seedType)
    {
        return CustomRecommentedFlags.Recommended;
    }

    /// <inheritdoc/>
    public void SetSeedPacketDefinition(PlantDefinition seedPacketDefinition)
    {
    }

    /// <inheritdoc/>
    public void InitializeArena(VersusMode versusMode)
    {
        Mode = DebugModes.Default;
        SetMode();
    }

    /// <inheritdoc/>
    public void UpdateArena(VersusMode versusMode)
    {
        versusMode.m_board.mApp.BackgroundController.EnableBowlingLine(true, 515);

        foreach (var money in Instances.GameplayActivity.Board.mSunMoney.m_values)
        {
            money.Amount = 999;
        }

        foreach (var seedBank in Instances.GameplayActivity.Board.SeedBanks.m_values)
        {
            foreach (var seed in seedBank.SeedPackets)
            {
                seed.mRefreshTime = 0;
            }
        }

        if (ReplantedLobby.AmLobbyHost())
        {
            if (VersusState.IsInGameplay && !Instances.GameplayActivity.Board.mPaused)
            {
                if (Keyboard.current.minusKey.wasPressedThisFrame)
                {
                    VersusGameplayManager.EndGame(Instances.GameplayActivity.m_boardOffset.position, PlayerTeam.Plants);
                }

                if (Keyboard.current.equalsKey.wasPressedThisFrame)
                {
                    VersusGameplayManager.EndGame(Instances.GameplayActivity.m_boardOffset.position, PlayerTeam.Zombies);
                }
            }

            if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
            {
                Mode = Mode.Next();
                SetMode();
            }

            if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
            {
                Mode = Mode.Previous();
                SetMode();
            }

            if (Keyboard.current.downArrowKey.wasPressedThisFrame)
            {
                SetMode();
            }
        }
    }

    /// <inheritdoc/>
    public bool CanBePlacedAt(SeedType seedType, BoardUnitX boardUnitX, BoardUnitY boardUnitY) => true;

    private void SetMode()
    {
        if (!ReplantedLobby.AmLobbyHost())
            return;

        foreach (var networkobject in ReplantedLobby.LobbyData!.NetworkObjectsSpawned.Values)
        {
            networkobject.DespawnAndDestroy();
        }

        NetworkManager.SendInBufferMode(() =>
        {
            switch (Mode)
            {
                case DebugModes.Default:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 0, true);
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 1, true);
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 2, true);
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 3, true);
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 4, true);

                    SeedPacketDefinitions.SpawnZombie(ZombieType.Gravestone, 8, 1, true);
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Gravestone, 8, 3, true);

                    SeedPacketDefinitions.SpawnPlant(SeedType.Sunflower, 0, 1, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Sunflower, 0, 3, true);
                    break;
                case DebugModes.Gargantuar:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Gargantuar, 8, 1, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Gatlingpea, 0, 1, true);

                    SeedPacketDefinitions.SpawnZombie(ZombieType.Gargantuar, 8, 3, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 0, 3, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 1, 3, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 2, 3, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 3, 3, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 4, 3, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 5, 3, true);
                    break;
                case DebugModes.Yeti:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Yeti, 8, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 5, 2, true);
                    break;
                case DebugModes.Pogo:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Pogo, 7, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 0, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 1, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 2, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 3, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 4, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 5, 2, true);
                    break;
                case DebugModes.Catapult:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Catapult, 8, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 0, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Sunflower, 1, 2, true);
                    break;
                case DebugModes.Bobsled:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Zamboni, 8, 2, true);
                    break;
                case DebugModes.Polevaulter:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Polevaulter, 7, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 4, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 5, 2, true);
                    break;
                case DebugModes.Ladder:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Ladder, 7, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 4, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Wallnut, 5, 2, true);
                    break;
                case DebugModes.Bungee:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Bungee, 4, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Umbrella, 4, 2, true);
                    break;
                case DebugModes.Dancers:
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Dancer, 9, 2, true);
                    break;
                case DebugModes.Flag:
                    SeedPacketDefinitions.SpawnPlant(SeedType.Sunflower, 1, 0, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Sunflower, 2, 2, true);
                    SeedPacketDefinitions.SpawnPlant(SeedType.Sunflower, 3, 4, true);
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Flag, 9, 2, true);
                    break;
                case DebugModes.Garlic:
                    for (int column = 0; column < 6; column++)
                    {
                        for (int row = 0; row < Instances.GameplayActivity.Board.GetNumRows(); row++)
                        {
                            SeedPacketDefinitions.SpawnPlant(SeedType.Garlic, column, row, true);
                        }
                    }
                    SeedPacketDefinitions.SpawnZombie(ZombieType.Normal, 7, 2, true);
                    break;
                case DebugModes.Test:
                    break;
                default:
                    break;
            }
        });
    }
}
#endif