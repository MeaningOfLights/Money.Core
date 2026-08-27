using System.Globalization;
using System.Text;

namespace MoneyCore;

/// <summary>Formats monetary values as English words.</summary>
/// <remarks>
/// The formatter is immutable and thread-safe. Unit names are explicit because ISO currency
/// metadata does not define grammatical singular and plural forms.
/// </remarks>
public sealed class MoneyWordFormatter : ICustomFormatter, IFormatProvider
{
    private static readonly string[] Ones =
    [
        "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine",
        "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen",
        "Eighteen", "Nineteen",
    ];

    private static readonly string[] Tens =
    [
        "Zero", "Ten", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety",
    ];

    private static readonly string[] Scales =
    [
        "", "Thousand", "Million", "Billion", "Trillion", "Quadrillion", "Quintillion",
        "Sextillion", "Septillion", "Octillion",
    ];

    /// <summary>Initializes an English money formatter.</summary>
    /// <param name="currency">The currency whose units the formatter describes.</param>
    /// <param name="majorSingular">The singular name of the major currency unit.</param>
    /// <param name="majorPlural">The plural name of the major currency unit.</param>
    /// <param name="minorSingular">The singular name of the minor currency unit.</param>
    /// <param name="minorPlural">The plural name of the minor currency unit.</param>
    /// <param name="minorDecimalDigits">The number of decimal digits that form one minor unit, from zero through nine.</param>
    /// <exception cref="ArgumentException">The currency is uninitialized or a unit name is blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="minorDecimalDigits"/> is outside zero through nine.</exception>
    public MoneyWordFormatter(
        Currency currency,
        string majorSingular = "Dollar",
        string majorPlural = "Dollars",
        string minorSingular = "Cent",
        string minorPlural = "Cents",
        int minorDecimalDigits = 2)
    {
        currency.EnsureInitialized(nameof(currency));
        ArgumentException.ThrowIfNullOrWhiteSpace(majorSingular);
        ArgumentException.ThrowIfNullOrWhiteSpace(majorPlural);
        ArgumentException.ThrowIfNullOrWhiteSpace(minorSingular);
        ArgumentException.ThrowIfNullOrWhiteSpace(minorPlural);
        ArgumentOutOfRangeException.ThrowIfNegative(minorDecimalDigits);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minorDecimalDigits, 9);

        Currency = currency;
        MajorSingular = majorSingular;
        MajorPlural = majorPlural;
        MinorSingular = minorSingular;
        MinorPlural = minorPlural;
        MinorDecimalDigits = minorDecimalDigits;
    }

    /// <summary>Gets the currency whose unit names this formatter describes.</summary>
    public Currency Currency { get; }

    /// <summary>Gets the singular major-unit name.</summary>
    public string MajorSingular { get; }

    /// <summary>Gets the plural major-unit name.</summary>
    public string MajorPlural { get; }

    /// <summary>Gets the singular minor-unit name.</summary>
    public string MinorSingular { get; }

    /// <summary>Gets the plural minor-unit name.</summary>
    public string MinorPlural { get; }

    /// <summary>Gets the number of minor-unit decimal digits.</summary>
    public int MinorDecimalDigits { get; }

    /// <summary>Returns this instance when the requested format type is <see cref="ICustomFormatter"/>.</summary>
    /// <param name="formatType">The formatting service type requested by the caller.</param>
    /// <returns>This formatter for <see cref="ICustomFormatter"/>; otherwise <see langword="null"/>.</returns>
    public object? GetFormat(Type? formatType) => formatType == typeof(ICustomFormatter) ? this : null;

    /// <summary>Formats supported values as English money words and delegates unsupported formattable values.</summary>
    /// <param name="format">The format passed to unsupported <see cref="IFormattable"/> values.</param>
    /// <param name="arg">The value to format.</param>
    /// <param name="formatProvider">The provider supplied by the composite-formatting infrastructure.</param>
    /// <returns>The formatted representation, or an empty string when <paramref name="arg"/> is <see langword="null"/>.</returns>
    /// <exception cref="CurrencyMismatchException"><paramref name="arg"/> is money in another currency.</exception>
    public string Format(string? format, object? arg, IFormatProvider? formatProvider)
    {
        if (arg is Money money)
        {
            return Format(money);
        }

        if (arg is decimal amount)
        {
            return FormatAmount(amount);
        }

        if (arg is IFormattable formattable)
        {
            return formattable.ToString(format, CultureInfo.CurrentCulture);
        }

        return arg?.ToString() ?? string.Empty;
    }

    /// <summary>Formats a monetary value as English words.</summary>
    /// <param name="money">The monetary value to format.</param>
    /// <returns>The amount expressed using the configured English unit names.</returns>
    /// <exception cref="CurrencyMismatchException"><paramref name="money"/> uses a different currency.</exception>
    public string Format(Money money)
    {
        if (money.Currency != Currency)
        {
            throw new CurrencyMismatchException(Currency, money.Currency);
        }

        return FormatAmount(money.Amount);
    }

    private string FormatAmount(decimal amount)
    {
        var rounded = decimal.Round(amount, MinorDecimalDigits, MidpointRounding.AwayFromZero);
        var absolute = decimal.Abs(rounded);
        var major = decimal.Truncate(absolute);
        var factor = Pow10(MinorDecimalDigits);
        var minor = decimal.ToInt32((absolute - major) * factor);

        var result = new StringBuilder(128);
        if (rounded < 0)
        {
            result.Append("Minus ");
        }

        AppendWholeNumber(result, major);
        result.Append(' ').Append(major == 1m ? MajorSingular : MajorPlural);
        result.Append(" And ");
        AppendWholeNumber(result, minor);
        result.Append(' ').Append(minor == 1 ? MinorSingular : MinorPlural);
        return result.ToString();
    }

    private static void AppendWholeNumber(StringBuilder result, decimal value)
    {
        if (value == 0m)
        {
            result.Append(Ones[0]);
            return;
        }

        Span<int> groups = stackalloc int[Scales.Length];
        var groupCount = 0;
        while (value > 0m)
        {
            groups[groupCount++] = decimal.ToInt32(value % 1_000m);
            value = decimal.Truncate(value / 1_000m);
        }

        var needsSeparator = false;
        for (var index = groupCount - 1; index >= 0; index--)
        {
            var group = groups[index];
            if (group == 0)
            {
                continue;
            }

            if (needsSeparator)
            {
                result.Append(group < 100 ? " And " : " ");
            }

            AppendGroup(result, group);
            if (index > 0)
            {
                result.Append(' ').Append(Scales[index]);
            }

            needsSeparator = true;
        }
    }

    private static void AppendGroup(StringBuilder result, int value)
    {
        var hundreds = value / 100;
        var remainder = value % 100;
        if (hundreds > 0)
        {
            result.Append(Ones[hundreds]).Append(" Hundred");
            if (remainder > 0)
            {
                result.Append(" And ");
            }
        }

        if (remainder == 0)
        {
            return;
        }

        if (remainder < 20)
        {
            result.Append(Ones[remainder]);
            return;
        }

        result.Append(Tens[remainder / 10]);
        if (remainder % 10 != 0)
        {
            result.Append('-').Append(Ones[remainder % 10]);
        }
    }

    private static int Pow10(int exponent)
    {
        var result = 1;
        for (var index = 0; index < exponent; index++)
        {
            result *= 10;
        }

        return result;
    }
}
