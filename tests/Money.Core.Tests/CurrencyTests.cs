using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MoneyCore.Tests;

[TestClass]
public sealed class CurrencyTests
{
    [TestMethod]
    public void Constructor_NormalizesCodesAndSupportsNonRegionalIsoUnits()
    {
        Assert.AreEqual("USD", new Currency(" usd ").Code);
        Assert.AreEqual("XAU", new Currency("XAU").Code);
        Assert.AreEqual("XXX", new Currency("XXX").Code);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("US")]
    [DataRow("USDD")]
    [DataRow("U$D")]
    [DataRow("１２３")]
    public void Constructor_RejectsMalformedCodes(string code) =>
        Assert.Throws<ArgumentException>(() => new Currency(code));

    [TestMethod]
    public void DefaultValue_IsExplicitlyUninitialized()
    {
        var currency = default(Currency);

        Assert.IsFalse(currency.IsInitialized);
        Assert.Throws<InvalidOperationException>(() => currency.Code);
        Assert.Throws<ArgumentException>(() => new Money(1m, currency));
    }

    [TestMethod]
    public void FromCulture_RejectsNeutralAndInvariantCultures()
    {
        Assert.Throws<ArgumentException>(() => Currency.FromCulture(CultureInfo.InvariantCulture));
        Assert.Throws<ArgumentException>(() => Currency.FromCulture(CultureInfo.GetCultureInfo("en")));
    }

    [TestMethod]
    public void FromCultureAndRegion_ReturnExpectedIsoCode()
    {
        Assert.AreEqual(TestCurrencies.Aud, Currency.FromCulture(CultureInfo.GetCultureInfo("en-AU")));
        Assert.AreEqual(TestCurrencies.Usd, Currency.FromRegion(new RegionInfo("US")));
    }

    [TestMethod]
    public void ParseAndTryParse_NormalizeValidCodeAndRejectInvalidCode()
    {
        Assert.AreEqual(TestCurrencies.Usd, Currency.Parse(" usd ", CultureInfo.InvariantCulture));
        Assert.IsTrue(Currency.TryParse("  usd  ", CultureInfo.InvariantCulture, out var trimmedUsd));
        Assert.AreEqual(TestCurrencies.Usd, trimmedUsd);
        Assert.IsTrue(Currency.TryParse("AUD", CultureInfo.InvariantCulture, out var aud));
        Assert.AreEqual(TestCurrencies.Aud, aud);
        Assert.IsFalse(Currency.TryParse("A$D", CultureInfo.InvariantCulture, out var invalid));
        Assert.AreEqual(default, invalid);
        Assert.Throws<FormatException>(() => Currency.Parse("bad-code".AsSpan(), CultureInfo.InvariantCulture));
        Assert.AreEqual(TestCurrencies.Aud, Currency.Parse("aud".AsSpan(), CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void EqualityHashingAndOperators_UseNormalizedCode()
    {
        var lower = new Currency("usd");
        var upper = new Currency("USD");

        Assert.IsTrue(lower == upper);
        Assert.IsFalse(lower != upper);
        Assert.AreEqual(lower, upper);
        Assert.AreEqual(lower.GetHashCode(), upper.GetHashCode());
        Assert.IsFalse(lower.Equals("USD"));
        Assert.IsTrue(lower.Equals((object)upper));
        Assert.AreEqual(StringComparer.Ordinal.GetHashCode(string.Empty), default(Currency).GetHashCode());
    }

    [TestMethod]
    public void SpanFormatting_HonorsDestinationSizeContract()
    {
        Span<char> tooSmall = stackalloc char[2];
        Span<char> destination = stackalloc char[3];

        Assert.IsFalse(TestCurrencies.Aud.TryFormat(tooSmall, out var failedChars, default, null));
        Assert.AreEqual(0, failedChars);
        Assert.IsTrue(TestCurrencies.Aud.TryFormat(destination, out var charsWritten, default, null));
        Assert.AreEqual("AUD", destination[..charsWritten].ToString());
        Assert.AreEqual("AUD", TestCurrencies.Aud.ToString());
        Assert.AreEqual("AUD", TestCurrencies.Aud.ToString(null, null));
    }
}
