# Money.Core

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)
![tests](https://img.shields.io/badge/tests-51%20passing-2EA44F)
![line coverage](https://img.shields.io/badge/line%20coverage-100%25-2EA44F)
![branch coverage](https://img.shields.io/badge/branch%20coverage-100%25-2EA44F)
![license](https://img.shields.io/badge/license-MIT-blue)

An immutable, currency-safe, human-friendly money value for .NET 10.

`MoneyCore.Money` keeps a `decimal` amount and a normalized three-letter currency code together. It
rejects mixed-currency arithmetic, provides explicit deterministic round-trip text, validates localized
currency formatting, and delegates exchange-rate policy to the application.

```csharp
using MoneyCore;

var aud = new Currency("AUD");
var subtotal = new Money(19.95m, aud) * 3;
var total = subtotal + new Money(7.50m, aud);

Console.WriteLine(total);                            // $67.35 under en-AU
Console.WriteLine(total.ToCurrencyString("en-AU")); // $67.35
```

The API is designed to read like the financial operation it represents. Common work uses ordinary
arithmetic, clear domain names, and concise formatting without hiding currency identity or policy:

```csharp
var basket = unitPrice * quantity;
var total = basket + delivery;
var converted = total.ConvertTo(usd, exchangeRates);

Console.WriteLine(total.ToCurrencyString(australianCulture));
```

## Why Money.Core?

| Guarantee | Behavior |
| --- | --- |
| Currency-safe arithmetic | Addition, subtraction, ordering, ratios, and aggregation reject mixed currencies. |
| Immutable values | `Money` and `Currency` are readonly value types. |
| Humanized API | Arithmetic, `ConvertTo`, `ToCurrencyString`, and `Money.Zero` express intent directly. |
| Exact base-10 arithmetic | Amounts use `decimal`; no binary floating-point surprises. |
| Deterministic text | Explicit invariant formatting and parsing round-trip as `67.35 AUD`. |
| Safe localization | Currency formatting verifies that the culture uses the stored currency. |
| Explicit conversion policy | Rates and rounding remain behind `IMoneyConversionProvider`. |
| Honest currency codes | Codes follow the ISO 4217 shape; syntactic validation also permits new and private codes. |
| Governed public API | Roslyn API analysis detects accidental contract changes. |

```csharp
var aud = new Currency("AUD");
var usd = new Currency("USD");

var invoice = new Money(100m, aud);
var payment = new Money(100m, usd);

// Throws CurrencyMismatchException instead of silently combining currencies.
var invalid = invoice + payment;
```

## Formatting and parsing

A `decimal` has no currency identity. Its culture supplies only a symbol and number format:

```csharp
var amount = 1234.56m;
var australianCulture = CultureInfo.GetCultureInfo("en-AU");
var frenchCulture = CultureInfo.GetCultureInfo("fr-FR");

amount.ToString("C", australianCulture); // $1,234.56
amount.ToString("C", frenchCulture);     // 1 234,56 €
```

`Money` stores currency identity independently from presentation:

```csharp
var aud = new Currency("AUD");
var value = new Money(1234.56m, aud);
var australianCulture = CultureInfo.GetCultureInfo("en-AU");

value.ToString();                                          // $1,234.56 under en-AU
value.ToCurrencyString(australianCulture);                 // $1,234.56
value.ToString(null, CultureInfo.InvariantCulture);        // 1234.56 AUD
Money.Parse("1234.56 AUD", null);                         // deterministic representation
Money.Parse("$1,234.56", aud, australianCulture);         // localized input, explicit currency
```

Standard `"C"` formatting is also guarded. Formatting AUD with `en-US` fails because a locale must
never be allowed to silently change currency identity.

For natural-language output, `MoneyWordFormatter` understands major and minor denominations,
singular and plural forms, negatives, and currency-specific decimal digits:

```csharp
var words = new MoneyWordFormatter(aud);
Console.WriteLine(words.Format(total)); // Sixty-Seven Dollars And Thirty-Five Cents
```

## Currency conversion

Money.Core does not guess exchange rates or rounding rules:

```csharp
public sealed class ExchangeRates : IMoneyConversionProvider
{
    public Money Convert(Money money, Currency targetCurrency)
    {
        var rate = GetAuthoritativeRate(money.Currency, targetCurrency);
        var converted = decimal.Round(money.Amount * rate, 2, MidpointRounding.ToEven);
        return new Money(converted, targetCurrency);
    }
}
```

The library validates that a conversion provider returns the requested currency.

## Performance

The BenchmarkDotNet suite measures representative hot paths. Addition is allocation-free; parsing
and formatting allocate only their returned values.

![Mean benchmark operation time](docs/benchmarks/operation-time.svg)

![Managed allocation per operation](docs/benchmarks/managed-allocation.svg)

| Operation | Mean | Managed allocation |
| --- | ---: | ---: |
| Currency-checked addition | **5.935 ns** | **0 B** |
| Invariant formatting | 52.055 ns | 48 B |
| Validated localized formatting | 91.499 ns | 72 B |
| Invariant parsing | 94.927 ns | 32 B |

### Benchmark methodology

- BenchmarkDotNet 0.15.8 with `ShortRun` and `MemoryDiagnoser`.
- .NET 10.0.9, x64 RyuJIT x86-64-v3.
- Intel Core i7-10700, 8 physical cores and 16 logical cores.
- Windows 11 25H2.
- One launch, three warmup iterations, and three measured iterations per operation.
- Results are from one machine and are evidence for this build, not universal guarantees.

Run the same suite locally:

```powershell
dotnet run --project benchmarks/Money.Core.Benchmarks -c Release
```

See [benchmark source and full methodology](benchmarks/README.md).

## Quality gates

- **51 automated tests** across currency, arithmetic, conversion, parsing, formatting, serialization,
  word formatting, and XML documentation completeness.
- **100% line coverage and 100% branch coverage** for the library.
- Latest .NET analyzers with nullable analysis and warnings treated as errors.
- Roslyn public API compatibility analysis.
- Deterministic Release builds, NuGet package validation, XML documentation, and symbol packages.
- CLS-compliant public API.

Run the quality gates:

```powershell
dotnet build Money.Core.slnx -c Release
dotnet test Money.Core.slnx -c Release
dotnet test tests/Money.Core.Tests --collect:"XPlat Code Coverage" `
  --settings tests/Money.Core.Tests/coverage.runsettings
```

## Solution layout

| Project | Purpose |
| --- | --- |
| `src/Money.Core` | Library and reviewed public API manifest |
| `samples/Money.Core.Demo` | Runnable examples |
| `tests/Money.Core.Tests` | Behavioral, edge-case, serialization, and contract tests |
| `benchmarks/Money.Core.Benchmarks` | Reproducible BenchmarkDotNet performance suite |

## Domain decision: rounding

Money.Core deliberately does not round every operation to a currency's customary minor unit.
Financial systems differ on when and how rounding occurs. The library preserves the full precision of
`decimal`; applications apply their documented rounding policy at the correct business boundary.

## License

Money.Core is available under the [MIT License](LICENSE).
