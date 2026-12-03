using System.Text.RegularExpressions;
using Innovayse.Hostpanel.Plugins.DigiCert.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.DigiCert.Tests;

/// <summary>
/// What the marketplace shows for the plugin: the tags in <c>plugin.json</c> and the cover image in the
/// <c>screenshots</c> folder that ships in the package. The marketplace refuses a package whose tags or images break
/// its rules, so these tests fail first, in this repository, instead of at publish time.
/// </summary>
public sealed partial class PluginListingTests
{
    /// <summary>
    /// The most tags a manifest may list.
    /// </summary>
    private const int MaxTags = 10;

    /// <summary>
    /// The most screenshots the marketplace accepts.
    /// </summary>
    private const int MaxScreenshots = 10;

    /// <summary>
    /// The largest screenshot the marketplace accepts, in bytes (2 MiB).
    /// </summary>
    private const int MaxImageBytes = 2 * 1024 * 1024;

    /// <summary>
    /// The width every cover and screenshot of this plugin is rendered at, in pixels; the SVG sources in <c>design</c>
    /// use the same size.
    /// </summary>
    private const int ImageWidth = 1600;

    /// <summary>
    /// The height every cover and screenshot of this plugin is rendered at, in pixels.
    /// </summary>
    private const int ImageHeight = 1000;

    /// <summary>
    /// The cover file name.
    /// </summary>
    private const string CoverFile = "digicert-cover.webp";

    /// <summary>
    /// A tag: 2 to 30 lowercase letters, digits or hyphens.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[a-z0-9-]{2,30}$", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();

    /// <summary>
    /// Asserts that an image file is a real WebP inside the marketplace limits at the pinned size.
    /// </summary>
    /// <param name="path">The path of the image.</param>
    private static void AssertPinnedWebp(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var (width, height) = RepositoryFiles.WebpSize(bytes)
            ?? throw new InvalidOperationException(path + " is not a WebP image.");

        Assert.InRange(bytes.Length, 1, MaxImageBytes);
        Assert.Equal(ImageWidth, width);
        Assert.Equal(ImageHeight, height);
    }

    /// <summary>
    /// The manifest lists one to ten tags, each well formed, none twice.
    /// </summary>
    [Fact]
    public void Manifest_TheTags_AreWellFormed()
    {
        using var manifest = RepositoryFiles.ReadManifest();
        var tags = manifest.RootElement.GetProperty("tags").EnumerateArray()
            .Select(tag => tag.GetString() ?? string.Empty)
            .ToList();

        Assert.NotEmpty(tags);
        Assert.True(tags.Count <= MaxTags, "A manifest lists at most 10 tags.");
        Assert.Equal(tags.Count, tags.Distinct().Count());
        Assert.All(tags, tag => Assert.Matches(TagPattern(), tag));
    }

    /// <summary>
    /// The cover is a real WebP image inside the marketplace limits at the pinned size, in the folder that ships.
    /// </summary>
    [Fact]
    public void Cover_TheImage_IsAPinnedSizeWebpWithinTheLimits()
    {
        AssertPinnedWebp(RepositoryFiles.FilePath("screenshots", CoverFile));
    }

    /// <summary>
    /// Every image in the screenshots folder is a real WebP inside the marketplace limits at the pinned size, there are
    /// at most ten, and each has its editable SVG source in the design folder.
    /// </summary>
    [Fact]
    public void Screenshots_EveryImage_IsAPinnedSizeWebpWithItsSvgSource()
    {
        var files = Directory.GetFiles(RepositoryFiles.FilePath("screenshots"), "*.webp");

        Assert.InRange(files.Length, 2, MaxScreenshots);
        foreach (var file in files)
        {
            AssertPinnedWebp(file);
            var source = RepositoryFiles.FilePath("design", Path.GetFileNameWithoutExtension(file) + ".svg");
            Assert.True(File.Exists(source), file + " needs its SVG source");
        }
    }

    /// <summary>
    /// The editable source of the cover stays in the repository, so the picture can be changed without redrawing it.
    /// </summary>
    [Fact]
    public void Cover_TheSvgSource_StaysInTheRepository()
    {
        var path = RepositoryFiles.FilePath("design", "digicert-cover.svg");

        Assert.True(File.Exists(path));
        Assert.Contains("<svg", File.ReadAllText(path), StringComparison.Ordinal);
    }

    /// <summary>
    /// The icon is a real PNG whose width equals its height and is at least 32 pixels, so the marketplace and the host
    /// show it sharp at small sizes.
    /// </summary>
    [Fact]
    public void Icon_IsASquarePng()
    {
        // A PNG starts with an 8 byte signature, then the IHDR chunk whose width and height are big-endian 32 bit values.
        var header = File.ReadAllBytes(RepositoryFiles.ProjectFilePath("assets", "icon.png")).AsSpan(0, 24);
        Assert.True(
            header[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "The icon must be a PNG.");

        var width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(header[16..20]);
        var height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(header[20..24]);
        Assert.Equal(width, height);
        Assert.True(width >= 32, "The icon must stay readable when scaled down.");
    }

    /// <summary>
    /// The icon the package carries is the file the manifest names.
    /// </summary>
    [Fact]
    public void Manifest_NamesTheIconFile()
    {
        using var manifest = RepositoryFiles.ReadManifest();

        var icon = manifest.RootElement.GetProperty("icon").GetString();

        Assert.Equal("assets/icon.png", icon);
        Assert.NotNull(icon);
        Assert.True(File.Exists(RepositoryFiles.ProjectFilePath(icon.Split('/'))));
    }
}
