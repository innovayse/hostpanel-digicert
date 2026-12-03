using System.Globalization;
using Hostpanel.Sdk.Plugins.Store;
using Innovayse.Hostpanel.Plugins.DigiCert.Application.Interfaces;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure.Storage;

/// <summary>
/// The marks of an order in the host's plugin store, keyed <c>revoke-requested:{order id}</c>. Only an order id is stored,
/// never a CSR, a certificate or a contact.
/// </summary>
internal sealed class DigiCertMarkStore : IDigiCertMarks
{
    /// <summary>The key prefix of a filed revoke request.</summary>
    private const string RevokePrefix = "revoke-requested:";

    /// <summary>The value stored under a mark; only its presence counts.</summary>
    private const string Present = "1";

    /// <summary>The host's plugin-wide store.</summary>
    private readonly IPluginStore _store;

    /// <summary>Initializes the store.</summary>
    /// <param name="store">The host's plugin-wide store.</param>
    public DigiCertMarkStore(IPluginStore store)
    {
        _store = store;
    }

    /// <inheritdoc/>
    public async Task<bool> HasRevokeRequestAsync(long orderId, CancellationToken ct)
    {
        return await _store.GetAsync(Key(orderId), ct) is not null;
    }

    /// <inheritdoc/>
    public Task MarkRevokeRequestedAsync(long orderId, CancellationToken ct)
    {
        return _store.SetAsync(Key(orderId), Present, ct);
    }

    /// <inheritdoc/>
    public Task ClearRevokeRequestAsync(long orderId, CancellationToken ct)
    {
        return _store.RemoveAsync(Key(orderId), ct);
    }

    /// <summary>Builds the key of an order.</summary>
    /// <param name="orderId">The order id.</param>
    /// <returns>The key.</returns>
    private static string Key(long orderId)
    {
        return RevokePrefix + orderId.ToString(CultureInfo.InvariantCulture);
    }
}
