namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Configuration;

/// <summary>
/// How much of an answer the plugin reads and for how long. A larger or slower answer is thrown, so an API or a proxy
/// that is slow or endless cannot hold a worker.
/// </summary>
/// <param name="Deadline">The longest a call may take from sending the request to reading the last byte of the answer.</param>
/// <param name="MaxBodyBytes">The most bytes of an answer the plugin reads.</param>
internal sealed record DigiCertLimits(TimeSpan Deadline, int MaxBodyBytes)
{
    /// <summary>The seconds a call may take.</summary>
    private const int DeadlineSeconds = 30;

    /// <summary>The size of an answer the plugin reads at most, in bytes (4 MiB).</summary>
    private const int BodyBytes = 4 * 1024 * 1024;

    /// <summary>Gets the limits a provider uses.</summary>
    public static DigiCertLimits Default { get; } = new(TimeSpan.FromSeconds(DeadlineSeconds), BodyBytes);
}
