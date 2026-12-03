namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The answer of a call that returns a value: the value, or a clear, final failure.</summary>
/// <typeparam name="T">The kind of value.</typeparam>
/// <param name="Value">The value, or <see langword="null"/> when the call failed.</param>
/// <param name="Failure">The failure, or <see langword="null"/> when the call succeeded.</param>
public sealed record DigiCertResult<T>(T? Value, DigiCertFailure? Failure)
    where T : class
{
    /// <summary>Builds a successful answer.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The answer.</returns>
    public static DigiCertResult<T> Accept(T value)
    {
        return new DigiCertResult<T>(value, null);
    }

    /// <summary>Builds a failed answer.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The answer.</returns>
    public static DigiCertResult<T> Fail(DigiCertFailure failure)
    {
        return new DigiCertResult<T>(null, failure);
    }
}
