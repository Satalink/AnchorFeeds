using System.Text.Json;
using System.Text.RegularExpressions;
using AnchorFeeds.Models;
using YamlDotNet.Serialization;

namespace AnchorFeeds.Services;

public sealed class UserSkinDiscoveryResult
{
    public IReadOnlyList<SkinDefinition> Skins { get; init; } = [];
    public IReadOnlyList<string> Warnings { get; init; } = [];
    public IReadOnlyList<string> ScannedDirectories { get; init; } = [];
}

public static class UserSkinService
{
    public const int MaxManifestBytes = 64 * 1024;
    private static readonly Regex SkinIdPattern = new(
        "^[a-z0-9][a-z0-9._-]{0,63}$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".yaml", ".yml", ".json"
    };

    private static readonly IDeserializer YamlDeserializer = new DeserializerBuilder()
        .IgnoreUnmatchedProperties()
        .Build();

    public static string GetPortableSkinsDirectory(string? baseDirectory = null) =>
        Path.Combine(baseDirectory ?? AppContext.BaseDirectory, "skins");

    public static string GetInstalledSkinsDirectory() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "anchorfeeds",
            "skins");

    public static IReadOnlyList<string> ResolveSearchDirectories(bool portableMode, string? baseDirectory = null)
    {
        var directories = new List<string>();
        var portable = GetPortableSkinsDirectory(baseDirectory);
        var installed = GetInstalledSkinsDirectory();
        if (portableMode)
        {
            directories.Add(portable);
            directories.Add(installed);
        }
        else
        {
            directories.Add(installed);
            directories.Add(portable);
        }

        return directories
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static UserSkinDiscoveryResult Discover(bool portableMode, string? baseDirectory = null) =>
        Discover(ResolveSearchDirectories(portableMode, baseDirectory));

    public static UserSkinDiscoveryResult Discover(IEnumerable<string> directories)
    {
        var skins = new Dictionary<string, SkinDefinition>(StringComparer.OrdinalIgnoreCase);
        var warnings = new List<string>();
        var scanned = new List<string>();

        foreach (var directory in directories)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                continue;
            }

            scanned.Add(directory);
            if (!Directory.Exists(directory))
            {
                continue;
            }

            foreach (var manifestPath in EnumerateManifestPaths(directory, warnings))
            {
                try
                {
                    var skin = LoadManifest(manifestPath, directory);
                    skins[skin.Id] = skin;
                }
                catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or JsonException)
                {
                    warnings.Add($"Skipped skin '{manifestPath}': {ex.Message}");
                }
            }
        }

        return new UserSkinDiscoveryResult
        {
            Skins = skins.Values.OrderBy(skin => skin.DisplayName, StringComparer.OrdinalIgnoreCase).ToList(),
            Warnings = warnings,
            ScannedDirectories = scanned
        };
    }

    public static void RefreshCatalog(bool portableMode, string? baseDirectory = null)
    {
        var result = Discover(portableMode, baseDirectory);
        SkinCatalog.ReplaceUserSkins(result.Skins);
        foreach (var warning in result.Warnings)
        {
            DiagnosticLog.Write("Skins", warning);
        }
    }

    public static SkinDefinition LoadManifest(string manifestPath, string skinsRoot)
    {
        var fullManifestPath = Path.GetFullPath(manifestPath);
        var fullRoot = Path.GetFullPath(skinsRoot);
        if (!IsPathInsideRoot(fullManifestPath, fullRoot))
        {
            throw new InvalidDataException("Skin manifests must stay inside the skins directory.");
        }

        var extension = Path.GetExtension(fullManifestPath);
        if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidDataException("Skin manifests must be .yaml, .yml, or .json.");
        }

        var info = new FileInfo(fullManifestPath);
        if (!info.Exists)
        {
            throw new InvalidDataException("Skin manifest was not found.");
        }

        if (info.Length is <= 0 or > MaxManifestBytes)
        {
            throw new InvalidDataException($"Skin manifests must be between 1 and {MaxManifestBytes} bytes.");
        }

        var contents = File.ReadAllText(fullManifestPath);
        if (LooksLikeMarkupOrCode(contents))
        {
            throw new InvalidDataException("Skin manifests must be plain YAML or JSON token data.");
        }

        var manifest = extension.Equals(".json", StringComparison.OrdinalIgnoreCase)
            ? JsonSerializer.Deserialize<UserSkinManifest>(contents)
            : YamlDeserializer.Deserialize<UserSkinManifest>(contents);
        if (manifest is null)
        {
            throw new InvalidDataException("Skin manifest is empty or invalid.");
        }

        var folderId = InferIdFromPath(fullManifestPath, fullRoot);
        var id = SkinCatalog.Normalize(string.IsNullOrWhiteSpace(manifest.Id) ? folderId : manifest.Id);
        if (!SkinIdPattern.IsMatch(id) || SkinCatalog.IsBuiltInId(id))
        {
            throw new InvalidDataException("Skin id must be a short lowercase name such as 'studio-night' and cannot reuse a built-in skin id.");
        }

        var displayName = string.IsNullOrWhiteSpace(manifest.DisplayName) ? id : manifest.DisplayName.Trim();
        if (displayName.Length > 80)
        {
            throw new InvalidDataException("Skin display_name must be 80 characters or fewer.");
        }

        var tokens = (manifest.Tokens ?? new UserSkinTokenManifest())
            .ToOverrides()
            .MergeOnto(SkinCatalog.ClassicSkin.Tokens);
        tokens.Validate(id);

        ThemeTokens? defaultTheme = null;
        if (manifest.DefaultTheme is { } overlay && overlay.HasAnyValue())
        {
            defaultTheme = ThemeCatalog.NormalizeSkinDefaultPalette(overlay, $"{id} default_theme");
        }

        return new SkinDefinition
        {
            Id = id,
            DisplayName = displayName,
            ResourcePath = SkinCatalog.ClassicSkin.ResourcePath,
            Tokens = tokens,
            IsBuiltIn = false,
            SourcePath = fullManifestPath,
            DefaultTheme = defaultTheme
        };
    }

    private static IEnumerable<string> EnumerateManifestPaths(string directory, List<string> warnings)
    {
        IEnumerable<string> files;
        try
        {
            files = Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            warnings.Add($"Could not scan skins directory '{directory}': {ex.Message}");
            yield break;
        }

        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            if (name.Equals("README.md", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var extension = Path.GetExtension(file);
            if (!AllowedExtensions.Contains(extension))
            {
                continue;
            }

            var fileName = Path.GetFileNameWithoutExtension(file);
            var parent = Path.GetDirectoryName(file);
            var isRootManifest = string.Equals(Path.GetFullPath(parent ?? directory), Path.GetFullPath(directory), StringComparison.OrdinalIgnoreCase);
            var isFolderManifest = fileName.Equals("skin", StringComparison.OrdinalIgnoreCase);
            if (isRootManifest || isFolderManifest)
            {
                yield return file;
            }
        }
    }

    private static string InferIdFromPath(string manifestPath, string skinsRoot)
    {
        var fileName = Path.GetFileNameWithoutExtension(manifestPath);
        if (!fileName.Equals("skin", StringComparison.OrdinalIgnoreCase))
        {
            return SkinCatalog.Normalize(fileName);
        }

        var folder = Path.GetFileName(Path.GetDirectoryName(manifestPath) ?? skinsRoot);
        return SkinCatalog.Normalize(folder);
    }

    private static bool IsPathInsideRoot(string path, string root)
    {
        var normalizedRoot = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return path.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeMarkupOrCode(string contents)
    {
        var trimmed = contents.TrimStart();
        return trimmed.StartsWith('<') ||
               trimmed.Contains("<ResourceDictionary", StringComparison.OrdinalIgnoreCase) ||
               trimmed.Contains("<?xml", StringComparison.OrdinalIgnoreCase);
    }
}
