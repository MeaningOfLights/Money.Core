namespace MoneyCore;

/// <summary>Thrown when an operation combines monetary values in different currencies.</summary>
public sealed class CurrencyMismatchException : InvalidOperationException
{
    /// <summary>Initializes an exception with the default currency-mismatch message.</summary>
    public CurrencyMismatchException()
        : base("The operation requires values in the same currency.")
    {
    }

    /// <summary>Initializes an exception with a caller-supplied message.</summary>
    /// <param name="message">The message that describes the error.</param>
    public CurrencyMismatchException(string? message)
        : base(message)
    {
    }

    /// <summary>Initializes an exception with a caller-supplied message and inner exception.</summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The exception that caused this exception.</param>
    public CurrencyMismatchException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes an exception for the supplied currencies.</summary>
    /// <param name="expected">The currency required by the operation.</param>
    /// <param name="actual">The incompatible currency supplied to the operation.</param>
    public CurrencyMismatchException(Currency expected, Currency actual)
        : base($"Currency mismatch: expected {expected.Code}, but received {actual.Code}.")
    {
        Expected = expected;
        Actual = actual;
    }

    /// <summary>Gets the currency required by the operation, when available.</summary>
    public Currency Expected { get; }

    /// <summary>Gets the incompatible currency supplied to the operation, when available.</summary>
    public Currency Actual { get; }
}
