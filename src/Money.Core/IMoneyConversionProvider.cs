namespace MoneyCore;

/// <summary>Provides currency conversion for monetary values.</summary>
public interface IMoneyConversionProvider
{
    /// <summary>Converts <paramref name="money"/> to <paramref name="targetCurrency"/>.</summary>
    /// <param name="money">The source monetary value.</param>
    /// <param name="targetCurrency">The currency required for the returned value.</param>
    /// <returns>A monetary value denominated in <paramref name="targetCurrency"/>.</returns>
    Money Convert(Money money, Currency targetCurrency);
}
