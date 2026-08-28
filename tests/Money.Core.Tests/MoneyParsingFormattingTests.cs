using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static MoneyCore.Tests.TestCurrencies;

namespace MoneyCore.Tests;

[TestClass]
public sealed class MoneyParsingFormattingTests
{
    [TestMethod]
    public void LocalizedParse_UsesExplicitCurrencyAndCulture()
    {
        var result = Money.Parse("$1,234.56", Aud, CultureInfo.GetCultureInfo("en-AU"));

        Assert.AreEqual(new Money(1234.56m, Aud), result);
        Assert.IsFalse(Money.TryParse("not money", Aud, CultureInfo.InvariantCulture, out var invalid));
        Assert.AreEqual(default, invalid);
        Assert.Throws<FormatException>(() => Money.Parse("not money", Aud, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void InvariantParse_RejectsMalformedOrMissingComponents()
    {
        Assert.IsFalse(Money.TryParse("not money AUD", CultureInfo.InvariantCulture, out var invalidText));
        Assert.IsFalse(Money.TryParse("12", CultureInfo.InvariantCulture, out var missingCurrency));
        Assert.AreEqual(default, invalidText);
        Assert.AreEqual(default, missingCurrency);
        Assert.Throws<FormatException>(() => Money.Parse("invalid", CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void DefaultFormat_IsLocalizedAndNumericFormatsRemainAvailable()
    {
        var value = new Money(1234.5m, Aud);
        var previousCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-AU");
            Assert.AreEqual("$1,234.50", value.ToString());
            Assert.AreEqual("1234.50 AUD", value.ToString("F2", CultureInfo.InvariantCulture));
            Assert.AreEqual("1234.5 AUD", value.ToString(null, null));
            Assert.AreEqual("$1,234.50", value.ToCurrencyString(CultureInfo.GetCultureInfo("en-AU")));
            Assert.AreEqual("$1,234.50", value.ToCurrencyString("en-AU"));
            Assert.AreEqual("$1,234.50", value.ToString("C", CultureInfo.GetCultureInfo("en-AU")));
            Assert.AreEqual("$1,234.50", value.ToString("c2", CultureInfo.GetCultureInfo("en-AU")));
            StringAssert.EndsWith(value.ToString("Custom", CultureInfo.InvariantCulture), " AUD", StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [TestMethod]
    public void DefaultFormat_RoundTripsRepresentativeDecimalValues()
    {
        decimal[] amounts =
        [
            decimal.MinValue, -1_000_000.0001m, -0.0000000000000000000000000001m,
            0m, 0.0000000000000000000000000001m, 1.2300m, decimal.MaxValue,
        ];

        foreach (var amount in amounts)
        {
            var original = new Money(amount, Aud);
            var invariantText = original.ToString(null, CultureInfo.InvariantCulture);
            Assert.AreEqual(original, Money.Parse(invariantText, CultureInfo.InvariantCulture));
        }
    }

    [TestMethod]
    public void SpanFormatting_HonorsDestinationSizeContract()
    {
        var value = new Money(12.50m, Aud);
        Span<char> tooSmall = stackalloc char[2];
        Span<char> amountOnly = stackalloc char[7];
        Span<char> destination = stackalloc char[32];

        Assert.IsFalse(value.TryFormat(tooSmall, out var failedChars, "G", CultureInfo.InvariantCulture));
        Assert.AreEqual(0, failedChars);
        Assert.IsFalse(value.TryFormat(amountOnly, out var missingCurrencyChars, "G", CultureInfo.InvariantCulture));
        Assert.AreEqual(0, missingCurrencyChars);
        Assert.IsTrue(value.TryFormat(destination, out var charsWritten, "G", CultureInfo.InvariantCulture));
        Assert.AreEqual("12.50 AUD", destination[..charsWritten].ToString());
        Assert.IsTrue(value.TryFormat(destination, out var defaultCharsWritten, default, null));
        Assert.AreEqual("12.50 AUD", destination[..defaultCharsWritten].ToString());
        Assert.IsTrue(value.TryFormat(destination, out var currencyCharsWritten, "C", CultureInfo.GetCultureInfo("en-AU")));
        Assert.AreEqual("$12.50", destination[..currencyCharsWritten].ToString());
    }

    [TestMethod]
    public void SpanParse_HandlesValidAndInvalidInput()
    {
        Assert.AreEqual(new Money(42.5m, Aud), Money.Parse("42.5 AUD".AsSpan(), CultureInfo.InvariantCulture));
        Assert.AreEqual(new Money(42.5m, Aud), Money.Parse("42.5 AUD", null));
        Assert.Throws<FormatException>(() => Money.Parse("invalid".AsSpan(), CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void LocalizedFormatting_RejectsMismatchedOrInvalidCultures()
    {
        var value = new Money(1m, Aud);

        Assert.Throws<CurrencyMismatchException>(() => value.ToCurrencyString("en-US"));
        Assert.Throws<ArgumentException>(() => value.ToCurrencyString(" "));
        Assert.Throws<ArgumentException>(() => value.ToCurrencyString(CultureInfo.InvariantCulture));
        Assert.Throws<CurrencyMismatchException>(() => value.ToString("C", CultureInfo.GetCultureInfo("en-US")));
        Assert.Throws<ArgumentException>(() => value.ToString("C", null));
    }

    [TestMethod]
    public void DefaultMoney_IsRejectedWhenFormatted() =>
        Assert.Throws<InvalidOperationException>(() => default(Money).ToString());
}
