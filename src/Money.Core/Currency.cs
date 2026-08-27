using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Serialization;

namespace MoneyCore;

/// <summary>Identifies a currency using a normalized, three-letter code.</summary>
/// <remarks>
/// Codes use the shape prescribed by ISO 4217, but this type intentionally performs syntactic rather
/// than registry validation. That permits ISO units such as XAU and XXX, newly assigned codes, and
/// private codes used by closed financial systems.
/// </remarks>
public readonly struct Currency : IEquatable<Currency>, ISpanFormattable, ISpanParsable<Currency>
{
    private readonly string? _code;

    /// <summary>Initializes a currency from a three-letter currency code.</summary>
    /// <param name="code">The three-letter currency code to normalize and store.</param>
    /// <exception cref="ArgumentException"><paramref name="code"/> is not three ASCII letters.</exception>
    [JsonConstructor]
    public Currency(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        var normalizedCode = code.Trim().ToUpperInvariant();
        if (!IsValidCode(normalizedCode))
        {
            throw new ArgumentException("Currency codes must contain exactly three ASCII letters.", nameof(code));
        }

        _code = normalizedCode;
    }

    /// <summary>Gets the normalized three-letter currency code.</summary>
    public string Code => _code ?? throw new InvalidOperationException("An uninitialized currency has no code.");

    /// <summary>Gets whether this value was created with a valid currency code.</summary>
    public bool IsInitialized => _code is not null;

    /// <summary>Creates a currency from the region associated with a specific culture.</summary>
    /// <param name="culture">A specific culture whose region defines the currency.</param>
    /// <returns>The currency used by the culture's region.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="culture"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="culture"/> is neutral or invariant.</exception>
    public static Currency FromCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        if (culture.IsNeutralCulture || string.IsNullOrEmpty(culture.Name))
        {
            throw new ArgumentException("A currency requires a specific culture.", nameof(culture));
        }

        return new Currency(new RegionInfo(culture.Name).ISOCurrencySymbol);
    }

    /// <summary>Creates a currency from a region.</summary>
    /// <param name="region">The region whose currency is required.</param>
    /// <returns>The currency used by <paramref name="region"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="region"/> is <see langword="null"/>.</exception>
    public static Currency FromRegion(RegionInfo region)
    {
        ArgumentNullException.ThrowIfNull(region);
        return new Currency(region.ISOCurrencySymbol);
    }

#pragma warning disable CA1725 // Public parameter names favor descriptive IntelliSense over IParsable<T>'s legacy "s" name.
    /// <summary>Parses a three-letter currency code.</summary>
    /// <param name="text">The currency code to parse.</param>
    /// <param name="provider">Ignored; currency codes are culture-independent.</param>
    /// <returns>The parsed, normalized currency.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is null, empty, whitespace, or malformed.</exception>
    public static Currency Parse(string text, IFormatProvider? provider) => new(text);

    /// <summary>Attempts to parse a three-letter currency code.</summary>
    /// <param name="text">The currency code to parse.</param>
    /// <param name="provider">Ignored; currency codes are culture-independent.</param>
    /// <param name="result">The parsed currency when successful; otherwise the default value.</param>
    /// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, IFormatProvider? provider, out Currency result) =>
        TryParse(text.AsSpan(), provider, out result);

    /// <summary>Parses a three-letter currency code from a character span.</summary>
    /// <param name="text">The characters containing the currency code.</param>
    /// <param name="provider">Ignored; currency codes are culture-independent.</param>
    /// <returns>The parsed, normalized currency.</returns>
    /// <exception cref="FormatException"><paramref name="text"/> is malformed.</exception>
    public static Currency Parse(ReadOnlySpan<char> text, IFormatProvider? provider) =>
        TryParse(text, provider, out var result)
            ? result
            : throw new FormatException("The value is not a valid three-letter currency code.");

    /// <summary>Attempts to parse a three-letter currency code from a character span.</summary>
    /// <param name="text">The characters containing the currency code.</param>
    /// <param name="provider">Ignored; currency codes are culture-independent.</param>
    /// <param name="result">The parsed currency when successful; otherwise the default value.</param>
    /// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> text, IFormatProvider? provider, out Currency result)
    {
        result = default;
        text = TrimAsciiWhiteSpace(text);
        if (!IsValidCode(text))
        {
            return false;
        }

        Span<char> normalized = stackalloc char[3];
        for (var index = 0; index < normalized.Length; index++)
        {
            normalized[index] = char.ToUpperInvariant(text[index]);
        }

        result = new Currency(new string(normalized));
        return true;
    }
#pragma warning restore CA1725

    /// <summary>Determines whether this value and <paramref name="other"/> identify the same currency.</summary>
    /// <param name="other">The currency to compare with this value.</param>
    /// <returns><see langword="true"/> when the normalized codes are equal; otherwise <see langword="false"/>.</returns>
    public bool Equals(Currency other) => string.Equals(_code, other._code, StringComparison.Ordinal);

    /// <summary>Determines whether this value and <paramref name="obj"/> identify the same currency.</summary>
    /// <param name="obj">The object to compare with this value.</param>
    /// <returns><see langword="true"/> when <paramref name="obj"/> is an equal currency; otherwise <see langword="false"/>.</returns>
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Currency other && Equals(other);

    /// <summary>Returns a hash code for the normalized currency code.</summary>
    /// <returns>A hash code suitable for hash-based collections.</returns>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(_code ?? string.Empty);

    /// <summary>Returns the normalized three-letter currency code.</summary>
    /// <returns>The normalized currency code.</returns>
    public override string ToString() => Code;

    /// <summary>Returns the normalized three-letter currency code.</summary>
    /// <param name="format">Ignored; currency codes have one canonical representation.</param>
    /// <param name="formatProvider">Ignored; currency codes are culture-independent.</param>
    /// <returns>The normalized currency code.</returns>
    public string ToString(string? format, IFormatProvider? formatProvider) => Code;

    /// <summary>Writes the normalized currency code to a destination span.</summary>
    /// <param name="destination">The span that receives the three currency-code characters.</param>
    /// <param name="charsWritten">The number of characters written; zero when the destination is too small.</param>
    /// <param name="format">Ignored; currency codes have one canonical representation.</param>
    /// <param name="provider">Ignored; currency codes are culture-independent.</param>
    /// <returns><see langword="true"/> when the code fits in <paramref name="destination"/>; otherwise <see langword="false"/>.</returns>
    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        var code = Code.AsSpan();
        if (!code.TryCopyTo(destination))
        {
            charsWritten = 0;
            return false;
        }

        charsWritten = code.Length;
        return true;
    }

    /// <summary>Determines whether two values identify the same currency.</summary>
    /// <param name="left">The first currency.</param>
    /// <param name="right">The second currency.</param>
    /// <returns><see langword="true"/> when the currencies are equal; otherwise <see langword="false"/>.</returns>
    public static bool operator ==(Currency left, Currency right) => left.Equals(right);

    /// <summary>Determines whether two values identify different currencies.</summary>
    /// <param name="left">The first currency.</param>
    /// <param name="right">The second currency.</param>
    /// <returns><see langword="true"/> when the currencies differ; otherwise <see langword="false"/>.</returns>
    public static bool operator !=(Currency left, Currency right) => !left.Equals(right);

    private static bool IsValidCode(ReadOnlySpan<char> code) =>
        code.Length == 3 && char.IsAsciiLetter(code[0]) && char.IsAsciiLetter(code[1]) && char.IsAsciiLetter(code[2]);

    internal void EnsureInitialized(string parameterName)
    {
        if (!IsInitialized)
        {
            throw new ArgumentException("An initialized currency is required.", parameterName);
        }
    }

    private static ReadOnlySpan<char> TrimAsciiWhiteSpace(ReadOnlySpan<char> value)
    {
        while (!value.IsEmpty && char.IsWhiteSpace(value[0]))
        {
            value = value[1..];
        }

        while (!value.IsEmpty && char.IsWhiteSpace(value[^1]))
        {
            value = value[..^1];
        }

        return value;
    }
}
