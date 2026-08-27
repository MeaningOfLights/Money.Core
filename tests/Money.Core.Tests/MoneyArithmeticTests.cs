using Microsoft.VisualStudio.TestTools.UnitTesting;
using static MoneyCore.Tests.TestCurrencies;

namespace MoneyCore.Tests;

[TestClass]
public sealed class MoneyArithmeticTests
{
    [TestMethod]
    public void Operators_PreserveCurrencyAndCalculateExactDecimalResults()
    {
        var left = new Money(10.25m, Aud);
        var right = new Money(2m, Aud);

        Assert.AreEqual(new Money(12.25m, Aud), left + right);
        Assert.AreEqual(new Money(8.25m, Aud), left - right);
        Assert.AreEqual(new Money(20.50m, Aud), left * 2m);
        Assert.AreEqual(new Money(20.50m, Aud), 2m * left);
        Assert.AreEqual(new Money(5.125m, Aud), left / 2m);
        Assert.AreEqual(5.125m, left / right);
        Assert.AreEqual(new Money(-10.25m, Aud), -left);
    }

    [TestMethod]
    public void NamedMethods_MatchOperatorResults()
    {
        var left = new Money(10m, Aud);
        var right = new Money(4m, Aud);

        Assert.AreEqual(left + right, left.Add(right));
        Assert.AreEqual(left - right, left.Subtract(right));
        Assert.AreEqual(-left, left.Negate());
        Assert.AreEqual(left * 3m, left.Multiply(3m));
        Assert.AreEqual(left / 4m, left.Divide(4m));
        Assert.AreEqual(left / right, left.Divide(right));
    }

    [TestMethod]
    public void MixedCurrencies_ThrowDescriptiveException()
    {
        var exception = Assert.Throws<CurrencyMismatchException>(
            () => new Money(1m, Aud).Add(new Money(1m, Usd)));

        Assert.IsTrue(exception.Expected == Aud);
        Assert.IsTrue(exception.Actual == Usd);
        Assert.AreEqual("Currency mismatch: expected AUD, but received USD.", exception.Message);
    }

    [TestMethod]
    public void CurrencyMismatchException_ProvidesStandardExceptionConstructors()
    {
        var cause = new InvalidOperationException("rate unavailable");

        StringAssert.Contains(new CurrencyMismatchException().Message, "same currency", StringComparison.Ordinal);
        Assert.AreEqual("custom", new CurrencyMismatchException("custom").Message);
        Assert.AreSame(cause, new CurrencyMismatchException("custom", cause).InnerException);
    }

    [TestMethod]
    public void Comparison_OrdersSameCurrencyAndRejectsDifferentCurrencies()
    {
        var one = new Money(1m, Aud);
        var two = new Money(2m, Aud);

        Assert.IsTrue(one < two);
        Assert.IsTrue(one <= two);
        Assert.IsTrue(two > one);
        Assert.IsTrue(two >= one);
        Assert.AreEqual(-1, one.CompareTo(two));
        Assert.Throws<CurrencyMismatchException>(() => one.CompareTo(new Money(2m, Usd)));
    }

    [TestMethod]
    public void EqualityAndHashCode_UseAmountAndCurrency()
    {
        var left = new Money(12.50m, new Currency("usd"));
        var right = new Money(12.50m, Usd);

        Assert.IsTrue(left == right);
        Assert.IsFalse(left != right);
        Assert.AreEqual(left, right);
        Assert.AreEqual(left.GetHashCode(), right.GetHashCode());
        Assert.AreNotEqual(left, new Money(12.50m, Aud));
        Assert.IsFalse(left.Equals("12.50 USD"));
        Assert.IsTrue(left.Equals((object)right));
    }

    [TestMethod]
    public void Sum_AggregatesInOnePassAndRejectsInvalidInputs()
    {
        Assert.AreEqual(new Money(6m, Aud), Money.Sum(new Money(1m, Aud), new Money(2m, Aud), new Money(3m, Aud)));
        Assert.AreEqual(Money.Zero(Aud), new Money(0m, Aud));
        Assert.Throws<ArgumentException>(() => Money.Sum([]));
        Assert.Throws<CurrencyMismatchException>(() => Money.Sum(new Money(1m, Aud), new Money(1m, Usd)));
    }

    [TestMethod]
    public void DecimalOverflowAndDivideByZero_ArePreserved()
    {
        Assert.Throws<OverflowException>(() => new Money(decimal.MaxValue, Aud).Add(new Money(1m, Aud)));
        Assert.Throws<DivideByZeroException>(() => new Money(1m, Aud).Divide(0m));
        Assert.Throws<DivideByZeroException>(() => new Money(1m, Aud).Divide(Money.Zero(Aud)));
    }
}
