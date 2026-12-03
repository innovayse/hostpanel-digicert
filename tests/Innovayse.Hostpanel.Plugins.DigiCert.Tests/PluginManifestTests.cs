using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Certificates;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.DigiCert.Application;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests;

/// <summary>The shipped <c>plugin.json</c>: it must read as the SDK manifest and agree with the code.</summary>
public sealed class PluginManifestTests
{
    /// <summary>Reads the manifest the way the SDK types describe it.</summary>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Loads the manifest as written in the repository.</summary>
    /// <returns>The manifest.</returns>
    /// <exception cref="InvalidOperationException">The text is not a manifest.</exception>
    private static PluginManifest Load()
    {
        return JsonSerializer.Deserialize<PluginManifest>(RepositoryFiles.ReadManifestText(), Options)
            ?? throw new InvalidOperationException("plugin.json is empty.");
    }

    /// <summary>The manifest declares version 2, a provisioning plugin owned by Innovayse, and the id the provider names.</summary>
    [Fact]
    public void Manifest_DeclaresAV2ProvisioningPlugin()
    {
        var manifest = Load();

        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.Provisioning, manifest.Type);
        Assert.Equal(DigiCertProvisioningProvider.PluginId, manifest.Id);
        Assert.Equal("Innovayse", manifest.Author);
        Assert.Equal("1.0", manifest.SdkVersion);
    }

    /// <summary>The manifest promises the certificate and revoke capabilities only, with a well formed server module.</summary>
    [Fact]
    public void Manifest_DeclaresTheCertificateCapabilities()
    {
        var manifest = Load();

        Assert.Equal(new[] { PluginCapabilities.Certificate, PluginCapabilities.CertificateRevoke }, manifest.Capabilities.ToArray());
        Assert.Equal(new[] { "digicert" }, manifest.ServerModules.ToArray());
        Assert.Empty(PluginServerModules.Validate(manifest.ServerModules));
    }

    /// <summary>The entry point is the provider, which implements the certificate contract and no panel contract.</summary>
    [Fact]
    public void Manifest_EntryPointIsTheCertificateProvider()
    {
        var type = typeof(DigiCertProvisioningProvider).Assembly.GetType(Load().EntryPoint);

        Assert.Equal(typeof(DigiCertProvisioningProvider), type);
        Assert.True(typeof(IProvisioningCertificatePlugin).IsAssignableFrom(type));
        Assert.False(typeof(IProvisioningPanelPlugin).IsAssignableFrom(type));
    }

    /// <summary>The provider has the one public constructor the host activates.</summary>
    [Fact]
    public void Provider_HasOnePublicConstructorThatTakesTheTransport()
    {
        var constructor = Assert.Single(typeof(DigiCertProvisioningProvider).GetConstructors());

        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IPanelTransport));
    }

    /// <summary>The manifest version equals the assembly version.</summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(DigiCertProvisioningProvider).Assembly.GetName().Version;

        Assert.NotNull(assemblyVersion);
        Assert.Equal(Version.Parse(Load().Version), new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build));
    }

    /// <summary>The manifest the build copies beside the plugin is the one in the repository.</summary>
    [Fact]
    public void Manifest_CopiedBesideTheAssembly_IsTheRepositoryManifest()
    {
        var copied = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "plugin.json"));

        Assert.Equal(RepositoryFiles.ReadManifestText(), copied);
    }
}
