using Microsoft.VisualStudio.TestTools.UnitTesting;
using static MoneyCore.Tests.TestCurrencies;

namespace MoneyCore.Tests;

[TestClass]
public sealed class MoneyConversionTests
{
    [TestMethod]
    public void ConvertTo_UsesProviderAndSkipsNoOpConversion()
    {
        var provider = new StubConverter();
        var source = new Money(10m, Aud);

        Assert.AreEqual(source, source.ConvertTo(Aud, provider));
        Assert.AreEqual(0, provider.CallCount);
        Assert.AreEqual(new Money(6.50m, Usd), source.ConvertTo(Usd, provider));
        Assert.AreEqual(1, provider.CallCount);
    }

    [TestMethod]
    public void ConvertTo_RejectsProviderReturningWrongCurrency()
    {
        var source = new Money(10m, Aud);
        Assert.Throws<InvalidOperationException>(() => source.ConvertTo(Usd, new WrongCurrencyConverter()));
    }

    [TestMethod]
    public void ConvertTo_RejectsNullProvider() =>
        Assert.Throws<ArgumentNullException>(() => new Money(10m, Aud).ConvertTo(Usd, null!));

    private sealed class StubConverter : IMoneyConversionProvider
    {
        public int CallCount { get; private set; }

        public Money Convert(Money money, Currency targetCurrency)
        {
            CallCount++;
            return new Money(money.Amount * 0.65m, targetCurrency);
        }
    }

    private sealed class WrongCurrencyConverter : IMoneyConversionProvider
    {
        public Money Convert(Money money, Currency targetCurrency) => new(money.Amount, Aud);
    }
}
