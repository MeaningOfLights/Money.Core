using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static MoneyCore.Tests.TestCurrencies;

namespace MoneyCore.Tests;

[TestClass]
public sealed class MoneySerializationTests
{
    [TestMethod]
    public void SystemTextJson_RoundTripsPublicValueContract()
    {
        var original = new Money(1234.5678m, Aud);

        var json = JsonSerializer.Serialize(original);
        var result = JsonSerializer.Deserialize<Money>(json);

        Assert.AreEqual(original, result);
    }

    [TestMethod]
    public void SystemTextJson_RejectsUninitializedCurrency() =>
        Assert.Throws<ArgumentNullException>(() => JsonSerializer.Deserialize<Money>("{\"Amount\":1,\"Currency\":{}}"));
}
