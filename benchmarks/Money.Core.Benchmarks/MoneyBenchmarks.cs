using System.Globalization;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

namespace MoneyCore.Benchmarks;

/// <summary>Measures representative operations used by consumers of the value type.</summary>
[MemoryDiagnoser]
[ShortRunJob]
public class MoneyBenchmarks
{
    private static readonly Currency Aud = new("AUD");
    private static readonly CultureInfo AustralianCulture = CultureInfo.GetCultureInfo("en-AU");
    private readonly Money _left = new(1234.56m, Aud);
    private readonly Money _right = new(78.90m, Aud);

    /// <summary>Measures currency-checked addition.</summary>
    [Benchmark]
    public Money Add() => _left + _right;

    /// <summary>Measures deterministic invariant formatting.</summary>
    [Benchmark]
    public string FormatInvariant() => _left.ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Measures validated localized currency formatting.</summary>
    [Benchmark]
    public string FormatLocalized() => _left.ToCurrencyString(AustralianCulture);

    /// <summary>Measures parsing the round-trippable representation.</summary>
    [Benchmark]
    public Money ParseInvariant() => Money.Parse("1234.56 AUD", CultureInfo.InvariantCulture);
}
