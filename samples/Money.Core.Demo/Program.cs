using System.Globalization;
using MoneyCore;

var aud = new Currency("AUD");
var usd = new Currency("USD");
var australianCulture = CultureInfo.GetCultureInfo("en-AU");
var americanCulture = CultureInfo.GetCultureInfo("en-US");
var frenchCulture = CultureInfo.GetCultureInfo("fr-FR");
CultureInfo.CurrentCulture = australianCulture;

// A decimal is only a number. Culture supplies presentation, not currency identity.
const decimal decimalValue = 1234.56m;
Console.WriteLine("Decimal formatted for Australia: " + decimalValue.ToString("C", australianCulture));
Console.WriteLine("Decimal formatted for the USA: " + decimalValue.ToString("C", americanCulture));
Console.WriteLine("Decimal formatted for France: " + decimalValue.ToString("C", frenchCulture));

// Money reads as a domain value: an amount together with its currency.
var australianMoney = new Money(decimalValue, aud);
Console.WriteLine("AUD with Australian locale: " + australianMoney.ToCurrencyString(australianCulture));
Console.WriteLine("AUD with the current locale: " + australianMoney.ToString());
Console.WriteLine("Round-trippable Money format: " + australianMoney.ToString(null, CultureInfo.InvariantCulture));

// Arithmetic reads like the calculation while remaining currency-safe.
var unitPrice = new Money(19.95m, aud);
var basket = unitPrice * 3;
var delivery = new Money(7.50m, aud);
var total = basket + delivery;

// Named cultures keep formatting calls short and make their intent obvious.
Console.WriteLine($"Unit price: {unitPrice.ToCurrencyString(australianCulture)}");
Console.WriteLine($"Order total: {total.ToCurrencyString(australianCulture)}");
Console.WriteLine($"Invariant amount: {total:N2}");

// Localized input remains explicit about both its currency and culture.
var parsed = Money.Parse("$1,234.56", aud, australianCulture);
Console.WriteLine($"Parsed: {parsed.Amount} {parsed.Currency}");

// Money can be expressed in natural language without losing currency safety.
var words = new MoneyWordFormatter(aud);
Console.WriteLine($"In words: {string.Format(words, "{0}", total)}");

// ConvertTo states the business intent; the application owns rates and rounding.
var converter = new FixedRateConverter(0.65m); // Replace with an authoritative rate provider in production.
var converted = total.ConvertTo(usd, converter);
Console.WriteLine($"Converted: {converted.ToCurrencyString(americanCulture)}");

// Invalid domain operations fail clearly instead of producing plausible nonsense.
try
{
    total.Add(new Money(10m, usd));
}
catch (CurrencyMismatchException exception)
{
    Console.WriteLine($"Safety check: {exception.Message}");
}

file sealed class FixedRateConverter(decimal audToUsdRate) : IMoneyConversionProvider
{
    public Money Convert(Money money, Currency targetCurrency) =>
        new(decimal.Round(money.Amount * audToUsdRate, 2, MidpointRounding.ToEven), targetCurrency);
}
