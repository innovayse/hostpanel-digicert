using System.Net;
using Innovayse.Hostpanel.Plugins.DigiCert.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Domain.Exceptions;

/// <summary>
/// An answer of CertCentral that leaves the outcome of an operation unknown: a rate limit, a server error, an error without
/// CertCentral's error body, an answer that is not the expected JSON or PEM, too large or too slow, or an API that cannot
/// be reached. The host treats the operation as unfinished and retries it, so an order never counts as issued on a guess.
/// The message names the operation, the HTTP status and a short problem, nothing else: no body, no address, no key, no
/// CSR. It never carries an inner exception, because the message of a transport fault holds the host and the port.
/// </summary>
public sealed class DigiCertApiException : Exception
{
    /// <summary>Initializes the exception for a problem with one call that has no HTTP status.</summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>get order</c>.</param>
    /// <param name="problem">What was wrong, in words that carry no vendor text and no caller value.</param>
    public DigiCertApiException(DigiCertApiFailureKind kind, string operation, string problem)
        : base($"DigiCert {operation}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>Initializes the exception for an answer of CertCentral.</summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call.</param>
    /// <param name="httpStatus">The HTTP status CertCentral answered.</param>
    /// <param name="problem">What was wrong, in words that carry no vendor text and no caller value.</param>
    public DigiCertApiException(DigiCertApiFailureKind kind, string operation, HttpStatusCode httpStatus, string problem)
        : base($"DigiCert {operation} failed with HTTP {(int)httpStatus}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>Gets why the outcome is unknown.</summary>
    public DigiCertApiFailureKind Kind { get; }
}
