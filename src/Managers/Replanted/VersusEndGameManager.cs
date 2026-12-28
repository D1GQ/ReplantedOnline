using Il2CppReloaded.Services;
using Il2CppTMPro;
using ReplantedOnline.Enums.Versus;
using ReplantedOnline.Modules.Modded.Instance;
using ReplantedOnline.Modules.Replanted;
using ReplantedOnline.MonoScripts.Modded;
using ReplantedOnline.Network.Replanted.Client;
using ReplantedOnline.Utilities.Modded;
using System.Collections;
using UnityEngine;
using static Il2CppReloaded.Constants;

namespace ReplantedOnline.Managers.Replanted;

/// <summary>
/// Manages end-game logic and win screen display for versus matches.
/// </summary>
internal static class VersusEndGameManager
{
    /// <summary>
    /// Ends the current game and initiates the end-game sequence.
    /// </summary>
    internal static void EndGame(PlayerTeam winningTeam)
    {
        // Might add win streaks later on, for now set to 0
        Instances.VersusDataModel.m_player1Model.m_winStreakModel.Value = 0;
        Instances.VersusDataModel.m_player2Model.m_winStreakModel.Value = 0;
        Instances.VersusDataModel.m_player1Model.m_hasWinStreakModel.Value = false;
        Instances.VersusDataModel.m_player2Model.m_hasWinStreakModel.Value = false;
        Instances.GameplayActivity.GameplayService.Player1VersusWinData = new();
        Instances.GameplayActivity.GameplayService.Player2VersusWinData = new();
        Instances.GameplayActivity.Player1VersusWinData = new();
        Instances.GameplayActivity.Player2VersusWinData = new();

        var audioService = Instances.GameplayActivity.m_audioService.Cast<AudioService>();
        audioService.m_audioSources.GetAudioSource(Sound.SOUND_WINMUSIC).Stop();
        audioService.m_audioSources.GetAudioSource(Sound.SOUND_LOSEMUSIC).Stop();

        // Play winning or losing sound 
        if (ReplantedLobby.IsOffline())
        {
            if (winningTeam == PlayerTeam.Plants)
            {
                audioService.PlaySample(Sound.SOUND_WINMUSIC);
            }
            else
            {
                audioService.PlaySample(Sound.SOUND_LOSEMUSIC);
            }
        }
        else
        {
            if (ReplantedLobby.LobbyData.TryGet(out var lobbyData))
            {
                foreach (var netClient in lobbyData.AllClients.Values)
                {
                    if (netClient.AmLocal && netClient.Team is not PlayerTeam.Spectators)
                    {
                        if (netClient.Team == winningTeam)
                        {
                            audioService.PlaySample(Sound.SOUND_WINMUSIC);
                        }
                        else
                        {
                            audioService.PlaySample(Sound.SOUND_LOSEMUSIC);
                        }
                    }
                }
            }
        }

        CoroutineManager.Instance.StartCoroutine(CoEndGame(winningTeam));
    }

    /// <summary>
    /// Coroutine that handles the delayed end-game transition.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private static IEnumerator CoEndGame(PlayerTeam winningTeam)
    {
        yield return new WaitForSeconds(3f);

        Instances.GameplayActivity.VersusMode.m_focusCircleController.gameObject.SetActive(false);
        Transitions.ToGameEnd(() =>
        {
            OnWinScreen(winningTeam);
        });
    }

    /// <summary>
    /// Sets up and displays the win screen with winner/loser information.
    /// </summary>
    private static void OnWinScreen(PlayerTeam winningTeam)
    {
        GameObject.Find("Panels/VersusPanels/P_VsWin/Canvas/Layout/Center/Buttons")?.SetActive(false);

        SetWinnerPanel(winningTeam);

        var winner = new NamePlate(1);
        var loser = new NamePlate(2);
        winner.Init();
        loser.Init();

        if (ReplantedLobby.IsOffline())
        {
            winner.SetPortrait(winningTeam);
            winner.DidWin();
            loser.SetPortrait(winningTeam.GetOppositeTeam());

            if (ReplantedClientData.LocalClient.TryGet(out var localClient) &&
                localClient.Team == winningTeam)
            {
                winner.SetName(Instances.UserService.ActiveUserProfile.mName);
                loser.SetName("Player 2");
            }
            else
            {
                winner.SetName("Player 2");
                loser.SetName(Instances.UserService.ActiveUserProfile.mName);
            }

            CoroutineManager.Instance.StartCoroutine(CoWinScreen());
            return;
        }

        if (ReplantedLobby.LobbyData.TryGet(out var lobbyData))
        {
            foreach (var netClient in lobbyData.AllClients.Values)
            {
                if (netClient.Team is not PlayerTeam.Spectators)
                {
                    if (netClient.Team == winningTeam)
                    {
                        winner.SetPortrait(netClient.Team);
                        winner.SetName(netClient.Name);
                        winner.DidWin();
                    }
                    else
                    {
                        loser.SetPortrait(winningTeam.GetOppositeTeam());
                        loser.SetName(netClient.Name);
                    }
                }
            }
        }

        CoroutineManager.Instance.StartCoroutine(CoWinScreen());
    }

    /// <summary>
    /// Coroutine that handles the win screen display duration and lobby reset.
    /// </summary>
    /// <returns>IEnumerator for coroutine execution.</returns>
    private static IEnumerator CoWinScreen()
    {
        yield return new WaitForSeconds(5f);

        if (ReplantedLobby.AmLobbyHost() && ReplantedLobby.LobbyData.TryGet(out var lobbyData))
        {
            lobbyData.ResetLobby();
        }
    }

    /// <summary>
    /// Sets the active winner panel based on which team won.
    /// </summary>
    private static void SetWinnerPanel(PlayerTeam winningTeam)
    {
        var Plants = GameObject.Find("Panels/VersusPanels/P_VsWin/Canvas/Layout/Center/Winner").transform.Find("Plants");
        var Zombies = GameObject.Find("Panels/VersusPanels/P_VsWin/Canvas/Layout/Center/Winner").transform.Find("Zombies");
        if (Plants != null && Zombies != null)
        {
            Plants.gameObject.SetActive(winningTeam is PlayerTeam.Plants);
            Zombies.gameObject.SetActive(winningTeam is PlayerTeam.Zombies);
        }
    }

    /// <summary>
    /// Represents a player nameplate on the win screen with team affiliation and win status.
    /// </summary>
    internal class NamePlate(int playerIndex)
    {
        /// <summary>
        /// The GameObject path for this nameplate.
        /// </summary>
        private readonly string path = $"Panels/VersusPanels/P_VsWin/Canvas/Layout/Center/NamePlates/Player{playerIndex}";

        /// <summary>
        /// Text display for the player's name.
        /// </summary>
        private TextMeshProUGUI NameDisplay = default!;

        /// <summary>
        /// Plant team frame GameObject.
        /// </summary>
        private GameObject PlantFrame = default!;

        /// <summary>
        /// Zombie team frame GameObject.
        /// </summary>
        private GameObject ZombieFrame = default!;

        /// <summary>
        /// Plant avatar GameObject.
        /// </summary>
        private GameObject PlantAvatar = default!;

        /// <summary>
        /// Zombie avatar GameObject.
        /// </summary>
        private GameObject ZombieAvatar = default!;

        /// <summary>
        /// Trophy GameObject.
        /// </summary>
        private GameObject Trophy = default!;

        /// <summary>
        /// Plant trophy GameObject.
        /// </summary>
        private GameObject PlantTrophy = default!;

        /// <summary>
        /// Zombie trophy GameObject.
        /// </summary>
        private GameObject ZombieTrophy = default!;

        /// <summary>
        /// Plant trophy count GameObject.
        /// </summary>
        private GameObject PlantTrophyCount = default!;

        /// <summary>
        /// Zombie trophy count GameObject.
        /// </summary>
        private GameObject ZombieTrophyCount = default!;

        /// <summary>
        /// Initializes the nameplate by finding and caching all relevant GameObjects.
        /// </summary>
        internal void Init()
        {
            var playerNamePlate = GameObject.Find(path);
            NameDisplay = playerNamePlate.transform.Find("HeaderLabel").GetComponentInChildren<TextMeshProUGUI>();
            PlantFrame = playerNamePlate.transform.Find("PlantFrame").gameObject;
            ZombieFrame = playerNamePlate.transform.Find("ZombieFrame").gameObject;
            PlantAvatar = playerNamePlate.transform.Find("PlayerAvatar/PlantAvatar").gameObject;
            ZombieAvatar = playerNamePlate.transform.Find("PlayerAvatar/ZombieAvatar").gameObject;

            Trophy = playerNamePlate.transform.Find("TrophyCount/Winner/Animator").gameObject;
            Trophy.SetActive(false);
            PlantTrophy = Trophy.transform.Find("Trophy/PlantTrophy").gameObject;
            ZombieTrophy = Trophy.transform.Find("Trophy/ZombieTrophy").gameObject;
            PlantTrophyCount = playerNamePlate.transform.Find("TrophyCount/TrophesCount/P_EntryWinCount_Plants").gameObject;
            ZombieTrophyCount = playerNamePlate.transform.Find("TrophyCount/TrophesCount/P_EntryWinCount_Zombies").gameObject;

            SetPortrait(PlayerTeam.None);
            SetWinStreak(0);
            SetName("???");
        }

        /// <summary>
        /// Sets the displayed name on the nameplate.
        /// </summary>
        /// <param name="name">The name to display.</param>
        internal void SetName(string name)
        {
            NameDisplay.text = name;
        }

        /// <summary>
        /// Configures the Portrait visuals base of team.
        /// </summary>
        internal void SetPortrait(PlayerTeam team)
        {
            switch (team)
            {
                case PlayerTeam.Plants:
                    PlantFrame.SetActive(true);
                    PlantAvatar.SetActive(true);
                    PlantTrophy.SetActive(true);
                    PlantTrophyCount.SetActive(true);
                    ZombieFrame.SetActive(false);
                    ZombieAvatar.SetActive(false);
                    ZombieTrophy.SetActive(false);
                    ZombieTrophyCount.SetActive(false);
                    break;
                case PlayerTeam.Zombies:
                    ZombieFrame.SetActive(true);
                    ZombieAvatar.SetActive(true);
                    ZombieTrophy.SetActive(true);
                    ZombieTrophyCount.SetActive(true);
                    PlantFrame.SetActive(false);
                    PlantAvatar.SetActive(false);
                    PlantTrophy.SetActive(false);
                    PlantTrophyCount.SetActive(false);
                    break;
                default:
                    PlantFrame.SetActive(false);
                    PlantAvatar.SetActive(false);
                    PlantTrophy.SetActive(false);
                    PlantTrophyCount.SetActive(false);
                    ZombieFrame.SetActive(false);
                    ZombieAvatar.SetActive(false);
                    ZombieTrophy.SetActive(false);
                    ZombieTrophyCount.SetActive(false);
                    break;
            }
        }

        /// <summary>
        /// Activates the winner indicator on the nameplate.
        /// </summary>
        internal void DidWin()
        {
            Trophy.SetActive(true);
        }

        /// <summary>
        /// Sets the win streak count for both Plant and Zombie trophies.
        /// </summary>
        /// <param name="count">The number of consecutive wins to display.</param>
        internal void SetWinStreak(int count)
        {
            SetTrophyCount(PlantTrophyCount, count);
            SetTrophyCount(ZombieTrophyCount, count);
        }

        /// <summary>
        /// Updates the trophy count display by recreating trophy child objects.
        /// </summary>
        /// <param name="trophyCountGo">The GameObject containing the trophy count display.</param>
        /// <param name="count">The new number of trophies to display.</param>
        private static void SetTrophyCount(GameObject trophyCountGo, int count)
        {
            GameObject countPrefab = trophyCountGo.transform.GetChild(0).gameObject;

            while (trophyCountGo.transform.childCount > 1)
            {
                var countChild = trophyCountGo.transform.GetChild(1);
                if (countChild != null)
                {
                    UnityEngine.Object.DestroyImmediate(countChild.gameObject);
                }
            }

            for (int i = 0; i < count; i++)
            {
                var countGo = UnityEngine.Object.Instantiate(countPrefab, countPrefab.transform.parent);
                countGo.gameObject.SetActive(true);
            }
        }
    }
}