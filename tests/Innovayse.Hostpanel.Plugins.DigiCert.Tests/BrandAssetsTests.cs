using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests;

/// <summary>
/// The DigiCert logo is the official one, unaltered, wherever the repository shows it.
/// </summary>
public sealed class BrandAssetsTests
{
    /// <summary>
    /// The SHA-256 of the logo's paths, each written as its fill, a bar, its path data and a line feed, in the order
    /// the official file lists them. It pins the path data and the color of the file the logo was taken from, so a
    /// redrawn or recolored logo fails.
    /// </summary>
    private const string OfficialLogoDigest = "d428f69b4a8e5bbf8eac4a5ecf2a12d2f1ac70f0fb7765b04bef1fde2156cd4b";

    /// <summary>
    /// The number of paths of the official logo.
    /// </summary>
    private const int OfficialPathCount = 10;

    /// <summary>
    /// The design sources that show the logo.
    /// </summary>
    private static readonly string[] DesignSources =
    [
        "digicert-cover.svg",
        "digicert-1-hero.svg",
        "digicert-2-settings.svg",
        "digicert-3-order.svg",
        "digicert-icon.svg",
    ];

    /// <summary>
    /// Reads the paths of an SVG file that carry the logo: every path with a fill.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The fill and path data of each path, in order.</returns>
    private static List<(string Fill, string Data)> LogoPaths(string path)
    {
        // XDocument.Load refuses a DTD by default, so the file cannot pull in anything external.
        return XDocument.Load(path).Descendants()
            .Where(element => element.Name.LocalName == "path" && element.Attribute("fill") is not null)
            .Select(element => (element.Attribute("fill")!.Value, element.Attribute("d")?.Value ?? string.Empty))
            .ToList();
    }

    /// <summary>
    /// Hashes the logo paths the way <see cref="OfficialLogoDigest"/> was made.
    /// </summary>
    /// <param name="paths">The paths.</param>
    /// <returns>The lower case hexadecimal digest.</returns>
    private static string Digest(IEnumerable<(string Fill, string Data)> paths)
    {
        var text = string.Concat(paths.Select(p => p.Fill + "|" + p.Data + "\n"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    /// <summary>
    /// Every design source, the icon's included, carries the official path data unchanged.
    /// </summary>
    [Fact]
    public void DesignSources_TheLogo_IsTheOfficialPathDataUnchanged()
    {
        foreach (var name in DesignSources)
        {
            var paths = LogoPaths(RepositoryFiles.FilePath("design", name));

            Assert.Equal(OfficialPathCount, paths.Count);
            Assert.Equal(OfficialLogoDigest, Digest(paths));
        }
    }

    /// <summary>
    /// The readme names where the logo came from.
    /// </summary>
    [Fact]
    public void Readme_TheBrandSection_NamesTheSourceOfTheLogo()
    {
        var readme = File.ReadAllText(RepositoryFiles.FilePath("README.md"));

        Assert.Contains(
            "https://www.digicert.com/content/dam/dcg/logos/digicert-logo-blue.svg",
            readme,
            StringComparison.Ordinal);
    }
}
