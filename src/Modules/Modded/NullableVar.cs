using System.Diagnostics.CodeAnalysis;

namespace ReplantedOnline.Modules.Modded;

/// <summary>
/// A wrapper class that holds a nullable reference value of type <typeparamref name="T"/>,
/// providing safe access patterns for potentially null values.
/// </summary>
/// <typeparam name="T">The reference type of the value being stored. Must be a class.</typeparam>>
/// <param name="defaultValue">
/// The default value to use when resetting. If omitted, the default is <see langword="null"/>.
/// </param>
public class NullableVar<T>(T? defaultValue = default) where T : class
{
    private T _value = defaultValue!;
    private readonly T? _defaultValue = defaultValue;

    /// <summary>
    /// Gets or sets the underlying value. May be <see langword="null"/>.
    /// </summary>
    /// <value>
    /// The stored value of type <typeparamref name="T"/>, or <see langword="null"/> if no value has been set.
    /// </value>
    public T? Value
    {
        get
        {
            return _value;
        }
        set
        {
            _value = value!;
        }
    }

    /// <summary>
    /// Resets the stored value back to the default value provided at construction.
    /// </summary>
    public void Reset()
    {
        _value = _defaultValue!;
    }

    /// <summary>
    /// Attempts to retrieve the stored value, returning <see langword="true"/> if the value is not <see langword="null"/>.
    /// </summary>
    /// <param name="value">
    /// When this method returns <see langword="true"/>, contains the stored value; otherwise, <see langword="null"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the stored value is not <see langword="null"/>; otherwise, <see langword="false"/>.
    /// </returns>
    public bool TryGet([NotNullWhen(true)] out T? value)
    {
        value = Value;
        return value is not null;
    }
}