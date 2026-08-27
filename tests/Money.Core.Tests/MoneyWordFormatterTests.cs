using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static MoneyCore.Tests.TestCurrencies;

namespace MoneyCore.Tests;

[TestClass]
public sealed class MoneyWordFormatterTests
{
    [TestMethod]
    [DataRow("0", "Zero Dollars And Zero Cents")]
    [DataRow("1.01", "One Dollar And One Cent")]
    [DataRow("19.95", "Nineteen Dollars And Ninety-Five Cents")]
    [DataRow("101.05", "One Hundred And One Dollars And Five Cents")]
    [DataRow("1001", "One Thousand And One Dollars And Zero Cents")]
    [DataRow("123456", "One Hundred And Twenty-Three Thousand Four Hundred And Fifty-Six Dollars And Zero Cents")]
    [DataRow("-12.345", "Minus Twelve Dollars And Thirty-Five Cents")]
    public void Format_ProducesExpectedEnglishWords(string input, string expected)
    {
        var formatter = new MoneyWordFormatter(Aud);
        var money = new Money(decimal.Parse(input, CultureInfo.InvariantCulture), Aud);

        Assert.AreEqual(expected, formatter.Format(money));
    }

    [TestMethod]
    public void Constructor_AllowsNonDollarUnitNames()
    {
        var formatter = new MoneyWordFormatter(new Currency("GBP"), "Pound", "Pounds", "Penny", "Pence");
        Assert.AreEqual("Two Pounds And One Penny", formatter.Format(new Money(2.01m, new Currency("GBP"))));
    }

    [TestMethod]
    public void Format_ImplementsCustomFormatterFallbackContracts()
    {
        var formatter = new MoneyWordFormatter(Aud);

        Assert.AreSame(formatter, formatter.GetFormat(typeof(ICustomFormatter)));
        Assert.IsNull(formatter.GetFormat(typeof(NumberFormatInfo)));
        Assert.AreEqual("Twelve Dollars And Fifty Cents", formatter.Format(null, 12.5m, formatter));
        Assert.AreEqual(
            "Twelve Dollars And Fifty Cents",
            formatter.Format(null, new Money(12.5m, Aud), formatter));
        Assert.AreEqual("42", formatter.Format(null, 42, formatter));
        Assert.AreEqual(string.Empty, formatter.Format(null, null, formatter));
        Assert.AreEqual("text", formatter.Format(null, "text", formatter));
    }

    [TestMethod]
    public void Format_IsSafeForConcurrentUse()
    {
        var formatter = new MoneyWordFormatter(Aud);
        var results = new string[1_000];

        Parallel.For(0, results.Length, index => results[index] = formatter.Format(new Money(index + 0.01m, Aud)));

        Assert.AreEqual("Zero Dollars And One Cent", results[0]);
        Assert.AreEqual("Nine Hundred And Ninety-Nine Dollars And One Cent", results[^1]);
    }

    [TestMethod]
    [DataRow("", "Dollars", "Cent", "Cents", 2)]
    [DataRow("Dollar", "", "Cent", "Cents", 2)]
    [DataRow("Dollar", "Dollars", "", "Cents", 2)]
    [DataRow("Dollar", "Dollars", "Cent", "", 2)]
    public void Constructor_RejectsBlankUnitNames(
        string majorSingular,
        string majorPlural,
        string minorSingular,
        string minorPlural,
        int digits) => Assert.Throws<ArgumentException>(() =>
            new MoneyWordFormatter(Aud, majorSingular, majorPlural, minorSingular, minorPlural, digits));

    [TestMethod]
    [DataRow(-1)]
    [DataRow(10)]
    public void Constructor_RejectsUnsupportedMinorDigits(int digits) => Assert.Throws<ArgumentOutOfRangeException>(() =>
        new MoneyWordFormatter(Aud, minorDecimalDigits: digits));

    [TestMethod]
    public void Format_RejectsMoneyInAnotherCurrency()
    {
        var formatter = new MoneyWordFormatter(Aud);
        Assert.Throws<CurrencyMismatchException>(() => formatter.Format(new Money(1m, Usd)));
    }
}
