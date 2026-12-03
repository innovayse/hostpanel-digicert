namespace Innovayse.Hostpanel.Plugins.DigiCert.Application.Interfaces;

/// <summary>
/// What the plugin remembers about an order between calls: that it is asking, or already asked, CertCentral to revoke the
/// certificate. The mark is stored before the request is sent, so a repeat after a lost answer or a crash, or while the
/// request waits for an administrator, does not file a second one.
/// </summary>
public interface IDigiCertMarks
{
    /// <summary>Tells whether a revoke request was sent, or may have been sent, for an order.</summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="true"/> when one was sent or may have been.</returns>
    Task<bool> HasRevokeRequestAsync(long orderId, CancellationToken ct);

    /// <summary>Records, before the request is sent, that a revoke request is being filed for an order.</summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the mark is stored.</returns>
    Task MarkRevokeRequestedAsync(long orderId, CancellationToken ct);

    /// <summary>Forgets the revoke request of an order, once CertCentral refused it and nothing was filed.</summary>
    /// <param name="orderId">The order id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the mark is removed.</returns>
    Task ClearRevokeRequestAsync(long orderId, CancellationToken ct);
}
