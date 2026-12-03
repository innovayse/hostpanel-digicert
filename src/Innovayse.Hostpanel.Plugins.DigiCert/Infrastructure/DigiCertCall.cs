using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Infrastructure;

/// <summary>One call to the Services API, described before it is sent.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Operation">The label of the call, one of the labels in <c>DigiCertWireWords</c>, used in log lines and exception messages.</param>
/// <param name="Path">The path below <c>services/v2</c>.</param>
/// <param name="Body">The JSON text sent as the body, or <see langword="null"/> for none. It may hold a CSR and is never logged.</param>
/// <param name="ExpectsJson">Whether the answer is JSON (every call but the PEM download).</param>
internal sealed record DigiCertCall(HttpMethod Method, string Operation, string Path, string? Body, bool ExpectsJson)
{
    /// <summary>Describes a read that answers JSON.</summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <returns>The call.</returns>
    public static DigiCertCall Get(string operation, string path)
    {
        return new DigiCertCall(HttpMethod.Get, operation, path, null, true);
    }

    /// <summary>Describes a read that answers a PEM file.</summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <returns>The call.</returns>
    public static DigiCertCall GetText(string operation, string path)
    {
        return new DigiCertCall(HttpMethod.Get, operation, path, null, false);
    }

    /// <summary>Describes a call with a JSON body.</summary>
    /// <typeparam name="TBody">The Wire record of the body.</typeparam>
    /// <param name="method">The HTTP method.</param>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static DigiCertCall Send<TBody>(HttpMethod method, string operation, string path, TBody body)
        where TBody : class
    {
        return new DigiCertCall(method, operation, path, JsonSerializer.Serialize(body, DigiCertJson.Options), true);
    }

    /// <summary>Describes a <c>PUT</c> without a body.</summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path.</param>
    /// <returns>The call.</returns>
    public static DigiCertCall Put(string operation, string path)
    {
        return new DigiCertCall(HttpMethod.Put, operation, path, null, true);
    }

    /// <summary>Describes the call without its body, which may hold a CSR or contacts.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"DigiCertCall {{ Method = {Method}, Operation = {Operation}, Path = {Path}, Body = *** }}";
    }
}
