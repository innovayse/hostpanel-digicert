namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain;

/// <summary>The answer of a call that returns nothing the caller needs: accepted, or a clear, final failure.</summary>
/// <param name="Failure">The failure, or <see langword="null"/> when CertCentral accepted the call.</param>
public sealed record DigiCertResult(DigiCertFailure? Failure)
{
    /// <summary>Builds an accepted answer.</summary>
    /// <returns>The answer.</returns>
    public static DigiCertResult Accept()
    {
        return new DigiCertResult((DigiCertFailure?)null);
    }

    /// <summary>Builds a failed answer.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns>The answer.</returns>
    public static DigiCertResult Fail(DigiCertFailure failure)
    {
        return new DigiCertResult(failure);
    }
}
