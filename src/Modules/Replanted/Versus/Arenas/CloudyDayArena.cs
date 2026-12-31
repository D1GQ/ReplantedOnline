using Il2CppReloaded.Data;
using Il2CppReloaded.Gameplay;
using Il2CppReloaded.Services;
using ReplantedOnline.Attributes.Register;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Interfaces.Versus;
using ReplantedOnline.Managers.Replanted;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.MonoScripts.Modded;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Network.Replanted.Client.Routing;
using ReplantedOnline.Structs.Replanted;
using ReplantedOnline.Utilities.Modded;
using ReplantedOnline.Utilities.Unity;
using UnityEngine;

namespace ReplantedOnline.Modules.Replanted.Versus.Arenas;

[RegisterArena(ArenaType.CloudyDay)]
internal sealed class CloudyDayArena : IArena, IArenaData
{
    /// <inheritdoc/>
    public MusicTune Music => MusicTune.DayGrasswalk;

    /// <inheritdoc/>
    public SpawnType DefaultZombieSpawnType => SpawnType.RiseFromGround;

    /// <inheritdoc/>
    public QuickplaySeedTypes QuickPlayPlants => QuickplaySeedTypes.DefaultPlantQuickplaySeedTypes;

    /// <inheritdoc/>
    public QuickplaySeedTypes QuickPlayZombies => QuickplaySeedTypes.DefaultZombieQuickplaySeedTypes;

    /// <inheritdoc/>
    public LevelEntryData GetLevelEntryData()
    {
        return LevelEntries.GetLevel("Level-CloudyDayLevel2")!;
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
        return IArena.DefaultGetRecommentedFlags(seedType, ArenaType.CloudyDay);
    }

    /// <inheritdoc/>
    public void InitializeArena(VersusMode versusMode)
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        if (!lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
            return;

        IsRaining = false;
        _nextWeatherChangeTime = versusModeConfig.CloudyDayArenaConfig.SunnyPhaseTime;

        if (ReplantedLobby.AmLobbyHost())
        {
            NetworkManager.SendInBufferMode(() =>
            {
                SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 0, true);
                SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 1, true);
                SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 2, true);
                SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 3, true);
                SeedPacketDefinitions.SpawnZombie(ZombieType.Target, 8, 4, true);

                SeedPacketDefinitions.SpawnZombie(ZombieType.Gravestone, 8, 1, true);
                SeedPacketDefinitions.SpawnZombie(ZombieType.Gravestone, 8, 3, true);

                SeedPacketDefinitions.SpawnPlant(SeedType.Sunflower, 0, 1, true);
                SeedPacketDefinitions.SpawnPlant(SeedType.Sunflower, 0, 3, true);
            });
        }
    }

    /// <inheritdoc/>
    public void UpdateArena(VersusMode versusMode)
    {
        versusMode.m_board.mApp.BackgroundController.EnableBowlingLine(true, 515);
        UpdateWeather(versusMode.m_app.m_cloudyDayMode);
    }

    internal static bool IsRaining;
    private float _nextWeatherChangeTime;
    private void UpdateWeather(CloudyDayMode cloudyDayMode)
    {
        if (VersusState.VersusTimeSynced > _nextWeatherChangeTime - 3f)
        {
            if (!cloudyDayMode.m_wasMessageDisplayed)
            {
                cloudyDayMode.m_wasMessageDisplayed = true;
                if (!IsRaining)
                {
                    cloudyDayMode.m_app.Board.DisplayAdviceAgain(CloudyDayMode.CLOUDY_WEATHER_MESSAGE_ID, MessageStyle.BigMiddleFast, AdviceType.None);
                }
                else
                {
                    cloudyDayMode.m_app.Board.DisplayAdviceAgain(CloudyDayMode.SUNNY_WEATHER_MESSAGE_ID, MessageStyle.BigMiddleFast, AdviceType.None);
                }
                Instances.GameplayActivity.PlaySample(Il2CppReloaded.Constants.Sound.SOUND_FINALWAVE);
            }
        }

        if (VersusState.VersusTimeSynced > _nextWeatherChangeTime)
        {
            if (ReplantedLobby.LobbyData.TryGet(out var lobbyData) && lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
            {
                if (!IsRaining)
                {
                    SetCloudy(cloudyDayMode);
                    _nextWeatherChangeTime += versusModeConfig.CloudyDayArenaConfig.RainPhaseTime;
                }
                else
                {
                    SetSunny(cloudyDayMode);
                    _nextWeatherChangeTime += versusModeConfig.CloudyDayArenaConfig.SunnyPhaseTime;
                }
                cloudyDayMode.m_wasMessageDisplayed = false;
            }
        }
    }

    private static void SetCloudy(CloudyDayMode cloudyDayMode)
    {
        cloudyDayMode.m_currentWeatherChange = 1;
        cloudyDayMode.m_nextWeatherChangeWave = 0;
        CoroutineManager.Instance.StartCoroutine(CoroutineUtils.ExecuteAfterDelay(3f, () =>
        {
            IsRaining = true;
            UpdateNocturnalPlants(true);
            UpdateRefreshTimes(cloudyDayMode);
            UpdateSeedPackets(cloudyDayMode, true);
        }));
    }

    private static void SetSunny(CloudyDayMode cloudyDayMode)
    {
        cloudyDayMode.m_currentWeatherChange = 0;
        cloudyDayMode.m_nextWeatherChangeWave = -1;
        CoroutineManager.Instance.StartCoroutine(CoroutineUtils.ExecuteAfterDelay(3f, () =>
        {
            IsRaining = false;
            UpdateNocturnalPlants(false);
            UpdateRefreshTimes(cloudyDayMode);
            UpdateSeedPackets(cloudyDayMode, false);
        }));
    }

    private static void UpdateNocturnalPlants(bool awake)
    {
        foreach (var plant in Instances.GameplayActivity.Board.m_plants.EnumerateItems())
        {
            if (!Plant.IsNocturnal(plant.mSeedType))
                continue;

            plant.SetSleeping(!awake);
        }
    }

    private static void UpdateRefreshTimes(CloudyDayMode cloudyDayMode)
    {
        foreach (var seedBank in cloudyDayMode.m_board.SeedBanks.m_values)
        {
            foreach (var seedPacket in seedBank.SeedPackets)
            {
                if (seedPacket.mPacketType == SeedType.None)
                    continue;

                if (!seedPacket.mRefreshing)
                    continue;

                seedPacket.mRefreshTime = VersusGameplayManager.GetSeedPacketRefreshTime(seedPacket.mPacketType);
            }

        }
    }

    private static void UpdateSeedPackets(CloudyDayMode cloudyDayMode, bool cloudy)
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        if (!lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
            return;

        foreach (var seedBank in cloudyDayMode.m_board.SeedBanks.m_values)
        {
            foreach (var seedPacket in seedBank.mSeedPackets)
            {
                if (versusModeConfig.DisabledInSuddenDeath.Contains(seedPacket.PacketType)
                    && VersusState.VersusPhase == VersusPhase.SuddenDeath)
                    continue;

                if (!versusModeConfig.CloudyDayArenaConfig.DisabledSeedPacketsInRain.Contains(seedPacket.PacketType))
                    continue;

                seedBank.SetSeedPacketDisabled(seedPacket, cloudy);
            }
        }
    }

    internal static int GetCostReduction(SeedType seedType, int cost)
    {
        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return -1;

        if (!lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
            return -1;

        if (VersusState.VersusTimeSynced > 30f && IsRaining)
        {
            float reducedCost = cost * versusModeConfig.CloudyDayArenaConfig.CostReductionMultiplier;

            if (versusModeConfig.CloudyDayArenaConfig.CostReductionRoundStep > 0)
            {
                return (int)(Math.Round(reducedCost / versusModeConfig.CloudyDayArenaConfig.CostReductionRoundStep,
                    MidpointRounding.AwayFromZero) * versusModeConfig.CloudyDayArenaConfig.CostReductionRoundStep);
            }

            return (int)Math.Round(reducedCost, MidpointRounding.AwayFromZero);
        }
        else
        {
            return cost;
        }
    }

    internal static void ApplyRefreshTimeReduction(SeedType seedType, ref int refreshTime)
    {
        if (VersusState.ArenaSynced != ArenaType.CloudyDay)
            return;

        if (VersusState.VersusTimeSynced <= 30f)
            return;

        if (!IsRaining)
            return;

        if (!ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            return;

        if (!lobbyData.VersusModeConfig.TryGet(out var versusModeConfig))
            return;

        refreshTime = Mathf.Min(versusModeConfig.CloudyDayArenaConfig.RefreshTimeMaxValue,
            (int)(Math.Pow(refreshTime,
            versusModeConfig.CloudyDayArenaConfig.RefreshTimePower) * versusModeConfig.CloudyDayArenaConfig.RefreshTimeMultiplier));
    }

    /// <inheritdoc/>
    public bool CanBePlacedAt(SeedType seedType, BoardUnitX boardUnitX, BoardUnitY boardUnitY) => true;
}
