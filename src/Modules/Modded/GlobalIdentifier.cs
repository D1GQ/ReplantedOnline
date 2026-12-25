namespace ReplantedOnline.Modules.Modded;

/// <summary>
/// Assigns a stable, compact integer identifier to a string based GUID.
/// </summary>
public class GlobalIdentifier : IEquatable<GlobalIdentifier>, IComparable<GlobalIdentifier>
{
    /// <summary>
    /// Registry of all constructed identifiers.
    /// </summary>
    private static readonly Dictionary<int, List<GlobalIdentifier>> globalIdentifierLookup = [];

    /// <summary>
    /// Initializes a new <see cref="GlobalIdentifier"/> for the given GUID and type,
    /// registers it, and recomputes the integer values of every registered identifier.
    /// </summary>
    /// <param name="guid">The string GUID to identify. Ordering is by ordinal comparison.</param>
    /// <param name="type">The namespace in which this identifier is numbered.</param>
    public GlobalIdentifier(string guid, int type)
    {
        Guid = guid;
        if (!globalIdentifierLookup.TryGetValue(type, out var identifiers))
        {
            globalIdentifierLookup[type] = identifiers = [];
        }
        identifiers.Add(this);
        CalculateAllIdentifiers();
    }

    /// <summary>
    /// Resorts every type's identifiers by <see cref="Guid"/> (ordinal) and assigns
    /// sequential <see cref="Value"/>s starting at zero. Invoked on every construction.
    /// </summary>
    private static void CalculateAllIdentifiers()
    {
        foreach (var identifiersLookup in globalIdentifierLookup.Values)
        {
            var identifiers = identifiersLookup.OrderBy(id => id.Guid, StringComparer.Ordinal);
            uint nextId = 1;
            foreach (var identifier in identifiers)
            {
                identifier.Value = nextId;
                nextId++;
            }
        }
    }

    /// <summary>
    /// The sequential integer assigned to this identifier. May change when new
    /// identifiers are constructed.
    /// </summary>
    public uint Value { get; private set; }

    /// <summary>
    /// The string GUID this identifier represents.
    /// </summary>
    public string Guid { get; }

    /// <summary>
    /// Implicitly converts an identifier to its numeric <see cref="Value"/>.
    /// </summary>
    /// <param name="id">The identifier to convert.</param>
    public static implicit operator uint(GlobalIdentifier id) => id.Value;

    /// <summary>
    /// Determines equality by comparing <see cref="Value"/>.
    /// </summary>
    /// <param name="other">The identifier to compare against. Must not be <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if both identifiers have the same value.</returns>
    /// <exception cref="NullReferenceException">Thrown if <paramref name="other"/> is <see langword="null"/>.</exception>
    public bool Equals(GlobalIdentifier? other) => Value == other?.Value;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is GlobalIdentifier other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Value.GetHashCode();

    /// <summary>
    /// Compares identifiers by their numeric <see cref="Value"/>.
    /// </summary>
    /// <param name="other">The identifier to compare against.</param>
    /// <returns>A signed integer indicating relative order.</returns>
    public int CompareTo(GlobalIdentifier? other) => Value.CompareTo(other?.Value);

    /// <summary>
    /// Determines equality via <see cref="Equals(GlobalIdentifier)"/>.
    /// </summary>
    /// <exception cref="NullReferenceException">Thrown if <paramref name="left"/> is <see langword="null"/>.</exception>
    public static bool operator ==(GlobalIdentifier left, GlobalIdentifier right) => left.Equals(right);

    /// <summary>
    /// Determines inequality via <see cref="Equals(GlobalIdentifier)"/>.
    /// </summary>
    /// <exception cref="NullReferenceException">Thrown if <paramref name="left"/> is <see langword="null"/>.</exception>
    public static bool operator !=(GlobalIdentifier left, GlobalIdentifier right) => !left.Equals(right);

    /// <inheritdoc/>
    public override string ToString() => Value.ToString();
}