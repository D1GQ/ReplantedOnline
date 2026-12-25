namespace ReplantedOnline;

/// <inheritdoc/>
public partial class ReplantedOnlineMod
{
    /// <summary>
    /// Provides constant values used throughout Replanted Online.
    /// </summary>
    internal static class Constants
    {
        internal static class Assets
        {
            internal const string CUSTOM_ASSET_REF_GUID_PREFIX = "replant-online:";
            internal const int REGISTERED_MELON_MOD_GID_TYPE = 0;
        }

        internal static class Network
        {
            internal const uint NULL_NETWORK_OBJECT_ID = uint.MaxValue;
            internal const int NULL_NETWORK_COMPONENT_INDEX = -1;
            internal const int MAX_NETWORK_CHILDREN = 5;
            internal const string MOD_KEY = "mod";
            internal const string MOD_MODS_KEY = "mods";
            internal const string GAME_CODE_KEY = "game_code";

            internal static class ObjectStates
            {
                internal const string NULL_STATE = "null";
                internal const string UPDATE_STATE = "update";

                internal const string ZOMBIE_MIND_CONTROLLED_STATE = "mind_controlled";
                internal const string ZOMBIE_CHEWING_PLANT_STATE = "chewing_plant";
                internal const string ZOMBIE_MOWED_DOWN_STATE = "mowed_down";

                internal const string GARGANTUAR_SMASH_STATE = "gargantuar_smash";
                internal const string GARGANTUAR_TARGET_STATE = "gargantuar_target";

                internal const string LADDER_ZOMBIE_PLACED_LADDER = "placed_ladder";

                internal const string CHOMPER_BITE_STATE = "chomper_bite";
            }
        }

        internal static class Reloaded
        {
            internal const int DEFAULT_PLAYER_INDEX = -1;
            internal const int LOCAL_PLAYER_INDEX = 0;
            internal const int OPPONENT_PLAYER_INDEX = 1;
            internal const float X2_SEEDPACKET_COOLDOWN_TIME_END = 60f;
            internal const int PLANT_LAUNCHRATE_MULTIPLIER = 25;
            internal const float VERSUS_PRECOUNTDOWN_TIME = 4f;
            internal const int DANCER_NON_DANCING_FRAME = 11;
            internal const int DANCER_DANCING_FRAME = 12;
        }
    }
}
