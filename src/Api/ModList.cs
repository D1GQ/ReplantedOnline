using Semver;
using System.Text;
using static ReplantedOnline.Api.ReplantedOnlineApi;

namespace ReplantedOnline.Api;

/// <summary>
/// Represents a list of mods and their version information, with support for
/// serialization, deserialization, and comparison between mod lists.
/// </summary>
internal sealed class ModList
{
    /// <summary>
    /// The character used to separate individual mod entries in a serialized string.
    /// </summary>
    private const char MOD_SEPARATOR = ';';

    /// <summary>
    /// The character used to separate fields within a single mod entry.
    /// </summary>
    private const char FIELD_SEPARATOR = '|';

    /// <summary>
    /// The character used to escape special characters within field values.
    /// </summary>
    private const char ESCAPE_CHAR = '\\';

    /// <summary>
    /// Initializes a new, empty instance of the <see cref="ModList"/> class.
    /// </summary>
    internal ModList() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="ModList"/> class populated from
    /// the given collection of registered Melon mods.
    /// </summary>
    /// <param name="registeredMelonMods">The registered Melon mods to include in this list.</param>
    internal ModList(IEnumerable<RegisteredMelonMod> registeredMelonMods)
    {
        foreach (var registeredMelonMod in registeredMelonMods)
        {
            var melonInfo = registeredMelonMod.MelonMod.Info;
            var mod = new ModInfo(melonInfo.Name, melonInfo.SemanticVersion);
            Mods.Add(mod);
        }
    }

    /// <summary>
    /// The list of mods contained in this instance.
    /// </summary>
    internal readonly List<ModInfo> Mods = [];

    /// <summary>
    /// Serializes this mod list into a single string representation.
    /// </summary>
    /// <returns>A serialized string containing all mods in this list.</returns>
    internal string Serialize()
    {
        return string.Join(MOD_SEPARATOR, Mods.Select(m => m.Serialize()));
    }

    /// <summary>
    /// Deserializes a string representation into a new <see cref="ModList"/> instance.
    /// </summary>
    /// <param name="data">The serialized string to parse.</param>
    /// <returns>A new <see cref="ModList"/> containing the deserialized mods.</returns>
    internal static ModList Deserialize(string data)
    {
        var list = new ModList();

        if (string.IsNullOrEmpty(data))
        {
            return list;
        }

        foreach (var part in Split(data, MOD_SEPARATOR))
        {
            if (part.Length > 0)
            {
                list.Mods.Add(ModInfo.Deserialize(part));
            }
        }

        return list;
    }

    /// <summary>
    /// Escapes special characters in the given value so it can be safely serialized.
    /// </summary>
    /// <param name="value">The value to escape.</param>
    /// <returns>The escaped value.</returns>
    private static string Escape(string value)
    {
        var sb = new StringBuilder(value.Length);

        foreach (var c in value)
        {
            if (c == ESCAPE_CHAR || c == MOD_SEPARATOR || c == FIELD_SEPARATOR)
            {
                sb.Append(ESCAPE_CHAR);
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Unescapes a previously escaped value, restoring any special characters.
    /// </summary>
    /// <param name="value">The escaped value to unescape.</param>
    /// <returns>The unescaped value.</returns>
    private static string Unescape(string value)
    {
        var sb = new StringBuilder(value.Length);

        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == ESCAPE_CHAR && i + 1 < value.Length)
            {
                i++;
            }

            sb.Append(value[i]);
        }

        return sb.ToString();
    }

    /// <summary>
    /// Splits the given data by the specified separator, respecting escaped separators.
    /// </summary>
    /// <param name="data">The string to split.</param>
    /// <param name="separator">The separator character to split on.</param>
    /// <returns>A list of substrings split at unescaped separator occurrences.</returns>
    private static List<string> Split(string data, char separator)
    {
        var parts = new List<string>();
        var sb = new StringBuilder();

        for (var i = 0; i < data.Length; i++)
        {
            var c = data[i];

            if (c == ESCAPE_CHAR && i + 1 < data.Length)
            {
                sb.Append(c).Append(data[++i]);
            }
            else if (c == separator)
            {
                parts.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }

        parts.Add(sb.ToString());
        return parts;
    }

    /// <summary>
    /// Compares the mods in this list against another mod list, identifying mods present in only
    /// one of the lists and mods whose versions do not match.
    /// </summary>
    /// <param name="other">The other mod list to compare against.</param>
    /// <param name="missing">
    /// Outputs the mods present in only one of the two lists: mods in this list that are absent
    /// from <paramref name="other"/>, followed by mods in <paramref name="other"/> that are absent
    /// from this list.
    /// </param>
    /// <param name="versionMismatch">
    /// Outputs the mods present in both lists whose version precedence does not match.
    /// </param>
    /// <returns>
    /// <c>true</c> if there are any missing mods or version mismatches; otherwise, <c>false</c>.
    /// </returns>
    internal bool TryCompareMods(ModList other, out List<ModInfo> missing, out List<(ModInfo Mod, ModInfo Other)> versionMismatch)
    {
        missing = [];
        versionMismatch = [];

        var otherByName = other.Mods.GroupBy(m => m.Name).ToDictionary(g => g.Key, g => g.First());
        var names = new HashSet<string>();

        foreach (var mod in Mods)
        {
            names.Add(mod.Name);

            if (!otherByName.TryGetValue(mod.Name, out var otherMod))
            {
                missing.Add(mod);
            }
            else if (!mod.Version.PrecedenceMatches(otherMod.Version))
            {
                versionMismatch.Add((mod, otherMod));
            }
        }

        foreach (var otherMod in other.Mods)
        {
            if (!names.Contains(otherMod.Name))
            {
                missing.Add(otherMod);
            }
        }

        return missing.Count > 0 || versionMismatch.Count > 0;
    }

    /// <summary>
    /// Represents information about a single mod, including its name and semantic version.
    /// </summary>
    internal sealed class ModInfo
    {
        /// <summary>
        /// Initializes a new, empty instance of the <see cref="ModInfo"/> class.
        /// </summary>
        internal ModInfo() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="ModInfo"/> class with the specified
        /// name and version.
        /// </summary>
        /// <param name="name">The name of the mod.</param>
        /// <param name="version">The semantic version of the mod.</param>
        internal ModInfo(string name, SemVersion version)
        {
            Name = name;
            Version = version;
        }

        /// <summary>
        /// The name of the mod.
        /// </summary>
        internal string Name = string.Empty;

        /// <summary>
        /// The semantic version of the mod.
        /// </summary>
        internal SemVersion Version = new(0, 0, 0);

        /// <summary>
        /// Serializes this mod's information into a single string representation.
        /// </summary>
        /// <returns>A serialized string containing the mod's name and version.</returns>
        internal string Serialize()
        {
            return $"{Escape(Name)}{FIELD_SEPARATOR}{Escape(Version.ToString())}";
        }

        /// <summary>
        /// Deserializes a string representation into a new <see cref="ModInfo"/> instance.
        /// </summary>
        /// <param name="data">The serialized string to parse.</param>
        /// <returns>A new <see cref="ModInfo"/> containing the deserialized data.</returns>
        internal static ModInfo Deserialize(string data)
        {
            var fields = Split(data, FIELD_SEPARATOR);

            var version = new SemVersion(0, 0, 0);
            if (fields.Count > 1)
            {
                if (SemVersion.TryParse(Unescape(fields[1]), out var parsed))
                {
                    version = parsed;
                }
            }

            return new ModInfo
            {
                Name = Unescape(fields[0]),
                Version = version
            };
        }

        public override string ToString() => $"{Name} v{Version}";
    }
}