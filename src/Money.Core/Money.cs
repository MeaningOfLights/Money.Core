using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json.Serialization;

namespace MoneyCore;

/// <summary>
/// Represents an immutable decimal amount denominated in an ISO 4217 currency.
/// Currency is part of the value: arithmetic and ordering reject mismatched currencies.
/// </summary>
public readonly struct Money :
    IEquatable<Money>,
    IComparable<Money>,
    ISpanFormattable,
    IParsable<Money>,
    ISpanParsable<Money>
{
    /// <summary>Initializes a monetary value.</summary>
    /// <param name="amount">The decimal amount.</param>
    /// <param name="currency">The currency in which <paramref name="amount"/> is denominated.</param>
    /// <exception cref="ArgumentException"><paramref name="currency"/> is uninitialized.</exception>
    [JsonConstructor]
    public Money(decimal amount, Currency currency)
    {
        currency.EnsureInitialized(nameof(currency));
        Amount = amount;
        Currency = currency;
    }

    /// <summary>Gets the numeric amount.</summary>
    public decimal Amount { get; }

    /// <summary>Gets the ISO currency.</summary>
    public Currency Currency { get; }

    /// <summary>Creates a zero value in the specified currency.</summary>
    /// <param name="currency">The currency for the zero value.</param>
    /// <returns>A monetary value whose amount is zero.</returns>
    /// <exception cref="ArgumentException"><paramref name="currency"/> is uninitialized.</exception>
    public static Money Zero(Currency currency) => new(0m, currency);

    /// <summary>Converts this value using the supplied conversion policy.</summary>
    /// <param name="targetCurrency">The currency required for the returned value.</param>
    /// <param name="conversionProvider">The policy that supplies rates, calculation, and rounding.</param>
    /// <returns>This value when the currency already matches; otherwise the provider's validated result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="conversionProvider"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="targetCurrency"/> is uninitialized.</exception>
    /// <exception cref="InvalidOperationException">The provider returns a value in a currency other than <paramref name="targetCurrency"/>.</exception>
    public Money ConvertTo(Currency targetCurrency, IMoneyConversionProvider conversionProvider)
    {
        ArgumentNullException.ThrowIfNull(conversionProvider);
        targetCurrency.EnsureInitialized(nameof(targetCurrency));
        if (Currency == targetCurrency)
        {
            return this;
        }

        var converted = conversionProvider.Convert(this, targetCurrency);
        if (converted.Currency != targetCurrency)
        {
            throw new InvalidOperationException(
                $"The conversion provider returned {converted.Currency.Code}; {targetCurrency.Code} was required.");
        }

        return converted;
    }

    /// <summary>Adds values of the same currency.</summary>
    /// <param name="values">One or more monetary values to add.</param>
    /// <returns>The sum in the common currency.</returns>
    /// <exception cref="ArgumentException"><paramref name="values"/> is empty or contains an uninitialized currency.</exception>
    /// <exception cref="CurrencyMismatchException">The values do not all use the same currency.</exception>
    /// <exception cref="OverflowException">The sum exceeds the range of <see cref="decimal"/>.</exception>
    public static Money Sum(params ReadOnlySpan<Money> values)
    {
        if (values.IsEmpty)
        {
            throw new ArgumentException("At least one monetary value is required.", nameof(values));
        }

        var currency = values[0].Currency;
        decimal total = 0m;
        foreach (var value in values)
        {
            EnsureSameCurrency(currency, value.Currency);
            total += value.Amount;
        }

        return new Money(total, currency);
    }

    /// <summary>Compares this value with another value in the same currency.</summary>
    /// <param name="other">The monetary value to compare with this value.</param>
    /// <returns>A negative value, zero, or a positive value when this amount is less than, equal to, or greater than the other amount.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    public int CompareTo(Money other)
    {
        EnsureSameCurrency(Currency, other.Currency);
        return Amount.CompareTo(other.Amount);
    }

    /// <summary>Determines whether this value equals another monetary value.</summary>
    /// <param name="other">The monetary value to compare with this value.</param>
    /// <returns><see langword="true"/> when amount and currency are equal; otherwise <see langword="false"/>.</returns>
    public bool Equals(Money other) => Currency == other.Currency && Amount == other.Amount;

    /// <summary>Determines whether this value equals another object.</summary>
    /// <param name="obj">The object to compare with this value.</param>
    /// <returns><see langword="true"/> when the object is an equal monetary value; otherwise <see langword="false"/>.</returns>
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Money other && Equals(other);

    /// <summary>Returns a hash code derived from amount and currency.</summary>
    /// <returns>A hash code suitable for hash-based collections.</returns>
    public override int GetHashCode() => HashCode.Combine(Amount, Currency);

    /// <summary>Formats the value as currency using the current culture.</summary>
    /// <returns>The localized currency representation, such as <c>$67.35</c> under <c>en-AU</c>.</returns>
    /// <exception cref="ArgumentException">The current culture is neutral or invariant.</exception>
    /// <exception cref="CurrencyMismatchException">The current culture uses a different currency.</exception>
    public override string ToString()
    {
        _ = Currency.Code;
        return ToCurrencyString(CultureInfo.CurrentCulture);
    }

    /// <summary>Formats the amount and currency using the supplied numeric format.</summary>
    /// <param name="format">A standard or custom decimal format. Currency formats require a matching specific culture.</param>
    /// <param name="formatProvider">The numeric format provider, or a specific <see cref="CultureInfo"/> for currency formats.</param>
    /// <returns>The formatted monetary value.</returns>
    /// <exception cref="ArgumentException">A currency format lacks a specific culture.</exception>
    /// <exception cref="CurrencyMismatchException">A currency format uses a culture for another currency.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        format ??= "G";
        if (IsCurrencyFormat(format))
        {
            var culture = GetCurrencyCulture(formatProvider);
            return Amount.ToString(format, culture);
        }

        formatProvider ??= CultureInfo.InvariantCulture;
        return string.Concat(Amount.ToString(format, formatProvider), " ", Currency.Code);
    }

    /// <summary>Writes the formatted monetary value to a destination span.</summary>
    /// <param name="destination">The span that receives the formatted characters.</param>
    /// <param name="charsWritten">The number of characters written; zero when the destination is too small.</param>
    /// <param name="format">A standard or custom decimal format.</param>
    /// <param name="provider">The numeric format provider, or a specific <see cref="CultureInfo"/> for currency formats.</param>
    /// <returns><see langword="true"/> when formatting succeeds; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException">A currency format lacks a specific culture.</exception>
    /// <exception cref="CurrencyMismatchException">A currency format uses a culture for another currency.</exception>
    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        if (IsCurrencyFormat(format))
        {
            var culture = GetCurrencyCulture(provider);
            return Amount.TryFormat(destination, out charsWritten, format, culture);
        }

        if (!Amount.TryFormat(
                destination,
                out var amountCharsWritten,
                format.IsEmpty ? "G" : format,
                provider ?? CultureInfo.InvariantCulture))
        {
            charsWritten = 0;
            return false;
        }

        var remainder = destination[amountCharsWritten..];
        if (remainder.Length < 4)
        {
            charsWritten = 0;
            return false;
        }

        remainder[0] = ' ';
        Currency.Code.AsSpan().CopyTo(remainder[1..]);
        charsWritten = amountCharsWritten + 4;
        return true;
    }

    /// <summary>Formats the value using a culture whose regional currency matches this value.</summary>
    /// <param name="culture">The specific culture that supplies the currency format.</param>
    /// <returns>The localized currency representation.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="culture"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="culture"/> is neutral or invariant.</exception>
    /// <exception cref="CurrencyMismatchException">The culture uses a different currency.</exception>
    public string ToCurrencyString(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        var cultureCurrency = Currency.FromCulture(culture);
        EnsureSameCurrency(Currency, cultureCurrency);
        return Amount.ToString("C", culture);
    }

    /// <summary>Formats the value using a named culture whose regional currency matches this value.</summary>
    /// <param name="cultureName">The name of a specific culture, such as <c>en-AU</c>.</param>
    /// <exception cref="ArgumentException">The culture name is invalid or does not identify a specific culture.</exception>
    /// <exception cref="CurrencyMismatchException">The culture uses a different currency.</exception>
    /// <returns>The localized currency representation.</returns>
    public string ToCurrencyString(string cultureName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cultureName);
        return ToCurrencyString(CultureInfo.GetCultureInfo(cultureName));
    }

#pragma warning disable CA1725 // Public parameter names favor descriptive IntelliSense over IParsable<T>'s legacy "s" name.
    /// <summary>Parses an amount followed by a three-letter currency code.</summary>
    /// <param name="text">The monetary text to parse, such as <c>67.35 AUD</c>.</param>
    /// <param name="provider">The provider used to parse the numeric portion; invariant culture when <see langword="null"/>.</param>
    /// <returns>The parsed monetary value.</returns>
    /// <exception cref="FormatException"><paramref name="text"/> is not a valid monetary representation.</exception>
    public static Money Parse(string text, IFormatProvider? provider) =>
        TryParse(text, provider, out var result)
            ? result
            : throw new FormatException("The value is not a valid monetary amount.");

    /// <summary>Attempts to parse an amount followed by a three-letter currency code.</summary>
    /// <param name="text">The monetary text to parse.</param>
    /// <param name="provider">The provider used to parse the numeric portion; invariant culture when <see langword="null"/>.</param>
    /// <param name="result">The parsed value when successful; otherwise the default value.</param>
    /// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
    public static bool TryParse([NotNullWhen(true)] string? text, IFormatProvider? provider, out Money result) =>
        TryParse(text.AsSpan(), provider, out result);

    /// <summary>Parses an amount and currency code from a character span.</summary>
    /// <param name="text">The characters containing the monetary representation.</param>
    /// <param name="provider">The provider used to parse the numeric portion; invariant culture when <see langword="null"/>.</param>
    /// <returns>The parsed monetary value.</returns>
    /// <exception cref="FormatException"><paramref name="text"/> is not a valid monetary representation.</exception>
    public static Money Parse(ReadOnlySpan<char> text, IFormatProvider? provider) =>
        TryParse(text, provider, out var result)
            ? result
            : throw new FormatException("The value is not a valid monetary amount.");

    /// <summary>Attempts to parse an amount and currency code from a character span.</summary>
    /// <param name="text">The characters containing the monetary representation.</param>
    /// <param name="provider">The provider used to parse the numeric portion; invariant culture when <see langword="null"/>.</param>
    /// <param name="result">The parsed value when successful; otherwise the default value.</param>
    /// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> text, IFormatProvider? provider, out Money result)
    {
        result = default;
        text = text.Trim();
        var separator = text.LastIndexOf(' ');
        if (separator < 1 || !Currency.TryParse(text[(separator + 1)..], provider, out var currency))
        {
            return false;
        }

        var numberProvider = provider ?? CultureInfo.InvariantCulture;
        if (!decimal.TryParse(text[..separator], NumberStyles.Number, numberProvider, out var amount))
        {
            return false;
        }

        result = new Money(amount, currency);
        return true;
    }

    /// <summary>Parses a localized numeric or currency value into an explicitly supplied currency.</summary>
    /// <param name="text">The localized numeric or currency text.</param>
    /// <param name="currency">The explicit currency identity for the parsed amount.</param>
    /// <param name="provider">The provider used to interpret localized symbols and separators.</param>
    /// <returns>The parsed monetary value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="provider"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="currency"/> is uninitialized.</exception>
    /// <exception cref="FormatException"><paramref name="text"/> cannot be parsed with <paramref name="provider"/>.</exception>
    public static Money Parse(string text, Currency currency, IFormatProvider provider) =>
        TryParse(text, currency, provider, out var result)
            ? result
            : throw new FormatException("The value is not a valid monetary amount for the supplied culture.");

    /// <summary>Attempts to parse a localized numeric or currency value into an explicitly supplied currency.</summary>
    /// <param name="text">The localized numeric or currency text.</param>
    /// <param name="currency">The explicit currency identity for the parsed amount.</param>
    /// <param name="provider">The provider used to interpret localized symbols and separators.</param>
    /// <param name="result">The parsed value when successful; otherwise the default value.</param>
    /// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="provider"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="currency"/> is uninitialized.</exception>
    public static bool TryParse(
        [NotNullWhen(true)] string? text,
        Currency currency,
        IFormatProvider provider,
        out Money result)
    {
        ArgumentNullException.ThrowIfNull(provider);
        currency.EnsureInitialized(nameof(currency));
        result = default;
        if (!decimal.TryParse(text, NumberStyles.Currency, provider, out var amount))
        {
            return false;
        }

        result = new Money(amount, currency);
        return true;
    }
#pragma warning restore CA1725

    private static void EnsureSameCurrency(Currency expected, Currency actual)
    {
        expected.EnsureInitialized(nameof(expected));
        actual.EnsureInitialized(nameof(actual));
        if (expected != actual)
        {
            throw new CurrencyMismatchException(expected, actual);
        }
    }

    private CultureInfo GetCurrencyCulture(IFormatProvider? provider)
    {
        if (provider is not CultureInfo culture)
        {
            throw new ArgumentException("Currency formatting requires a specific CultureInfo.", nameof(provider));
        }

        var cultureCurrency = Currency.FromCulture(culture);
        EnsureSameCurrency(Currency, cultureCurrency);
        return culture;
    }

    private static bool IsCurrencyFormat(ReadOnlySpan<char> format)
    {
        if (format.IsEmpty || (format[0] != 'C' && format[0] != 'c'))
        {
            return false;
        }

        for (var index = 1; index < format.Length; index++)
        {
            if (!char.IsAsciiDigit(format[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Adds another value of the same currency.</summary>
    /// <param name="other">The value to add.</param>
    /// <returns>The sum in the common currency.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public Money Add(Money other) => this + other;

    /// <summary>Subtracts another value of the same currency.</summary>
    /// <param name="other">The value to subtract.</param>
    /// <returns>The difference in the common currency.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public Money Subtract(Money other) => this - other;

    /// <summary>Returns this value with its sign reversed.</summary>
    /// <returns>The negated monetary value.</returns>
    /// <exception cref="OverflowException">The amount cannot be negated.</exception>
    public Money Negate() => -this;

    /// <summary>Scales this value by a decimal multiplier.</summary>
    /// <param name="multiplier">The scalar multiplier.</param>
    /// <returns>The scaled value in the same currency.</returns>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public Money Multiply(decimal multiplier) => this * multiplier;

    /// <summary>Divides this value by a decimal scalar.</summary>
    /// <param name="divisor">The scalar divisor.</param>
    /// <returns>The scaled value in the same currency.</returns>
    /// <exception cref="DivideByZeroException"><paramref name="divisor"/> is zero.</exception>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public Money Divide(decimal divisor) => this / divisor;

    /// <summary>Returns the ratio to another value of the same currency.</summary>
    /// <param name="divisor">The monetary divisor.</param>
    /// <returns>The dimensionless ratio of the two amounts.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    /// <exception cref="DivideByZeroException"><paramref name="divisor"/>'s amount is zero.</exception>
    public decimal Divide(Money divisor) => this / divisor;

    /// <summary>Adds two values of the same currency.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns>The sum in the common currency.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public static Money operator +(Money left, Money right)
    {
        EnsureSameCurrency(left.Currency, right.Currency);
        return new Money(left.Amount + right.Amount, left.Currency);
    }

    /// <summary>Subtracts two values of the same currency.</summary>
    /// <param name="left">The value from which to subtract.</param>
    /// <param name="right">The value to subtract.</param>
    /// <returns>The difference in the common currency.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public static Money operator -(Money left, Money right)
    {
        EnsureSameCurrency(left.Currency, right.Currency);
        return new Money(left.Amount - right.Amount, left.Currency);
    }

    /// <summary>Negates a monetary value.</summary>
    /// <param name="value">The value to negate.</param>
    /// <returns>The value with its sign reversed.</returns>
    /// <exception cref="OverflowException">The amount cannot be negated.</exception>
    public static Money operator -(Money value) => new(-value.Amount, value.Currency);

    /// <summary>Scales a monetary value.</summary>
    /// <param name="money">The monetary value to scale.</param>
    /// <param name="multiplier">The scalar multiplier.</param>
    /// <returns>The scaled value in the same currency.</returns>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public static Money operator *(Money money, decimal multiplier) => new(money.Amount * multiplier, money.Currency);

    /// <summary>Scales a monetary value.</summary>
    /// <param name="multiplier">The scalar multiplier.</param>
    /// <param name="money">The monetary value to scale.</param>
    /// <returns>The scaled value in the same currency.</returns>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public static Money operator *(decimal multiplier, Money money) => money * multiplier;

    /// <summary>Divides a monetary value by a scalar.</summary>
    /// <param name="money">The monetary value to divide.</param>
    /// <param name="divisor">The scalar divisor.</param>
    /// <returns>The scaled value in the same currency.</returns>
    /// <exception cref="DivideByZeroException"><paramref name="divisor"/> is zero.</exception>
    /// <exception cref="OverflowException">The result exceeds the range of <see cref="decimal"/>.</exception>
    public static Money operator /(Money money, decimal divisor) => new(money.Amount / divisor, money.Currency);

    /// <summary>Returns the ratio between values of the same currency.</summary>
    /// <param name="dividend">The monetary dividend.</param>
    /// <param name="divisor">The monetary divisor.</param>
    /// <returns>The dimensionless ratio of the two amounts.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    /// <exception cref="DivideByZeroException"><paramref name="divisor"/>'s amount is zero.</exception>
    public static decimal operator /(Money dividend, Money divisor)
    {
        EnsureSameCurrency(dividend.Currency, divisor.Currency);
        return dividend.Amount / divisor.Amount;
    }

    /// <summary>Determines value equality, including currency.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when amount and currency are equal; otherwise <see langword="false"/>.</returns>
    public static bool operator ==(Money left, Money right) => left.Equals(right);

    /// <summary>Determines value inequality, including currency.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when amount or currency differs; otherwise <see langword="false"/>.</returns>
    public static bool operator !=(Money left, Money right) => !left.Equals(right);

    /// <summary>Compares values of the same currency.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is less than <paramref name="right"/>.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    public static bool operator <(Money left, Money right) => left.CompareTo(right) < 0;

    /// <summary>Compares values of the same currency.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is less than or equal to <paramref name="right"/>.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    public static bool operator <=(Money left, Money right) => left.CompareTo(right) <= 0;

    /// <summary>Compares values of the same currency.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is greater than <paramref name="right"/>.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    public static bool operator >(Money left, Money right) => left.CompareTo(right) > 0;

    /// <summary>Compares values of the same currency.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true"/> when <paramref name="left"/> is greater than or equal to <paramref name="right"/>.</returns>
    /// <exception cref="CurrencyMismatchException">The values use different currencies.</exception>
    public static bool operator >=(Money left, Money right) => left.CompareTo(right) >= 0;
}
