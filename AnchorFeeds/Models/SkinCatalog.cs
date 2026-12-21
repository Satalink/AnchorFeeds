namespace AnchorFeeds.Models;

public static class SkinCatalog
{
    public const string Classic = "classic";
    public const string DefaultSkin = Classic;

    // PR 2 will register BroadcastStudio, ModernGlass, and EditorialDesk here and drop in matching
    // ResourceDictionaries under Themes/Skins.
    public static SkinDefinition ClassicSkin { get; } = new()
    {
        Id = Classic,
        DisplayName = "Classic",
        ResourcePath = "/Themes/Skins/Classic.xaml",
        IsBuiltIn = true,
        Tokens = new SkinTokens
        {
            HeadlineFontFamily = "Segoe UI",
            HeadlineFontSize = 18,
            BodyFontFamily = "Segoe UI",
            BodyFontSize = 12,
            CardCornerRadius = 8,
            ButtonCornerRadius = 0,
            InputCornerRadius = 0,
            WindowCornerRadius = 0,
            ContentSpacing = 16,
            ControlSpacing = 8,
            BorderThickness = 1,
            CardElevation = "none",
            PlayerBarStyle = "classic",
            BackdropCapability = "none",
            TitleBarHeight = 36
        }
    };

    private static readonly object Gate = new();
    private static List<SkinDefinition> _registered = [ClassicSkin];

    public static IReadOnlyList<SkinDefinition> Registered
    {
        get
        {
            lock (Gate)
            {
                return _registered.ToList();
            }
        }
    }

    public static void ReplaceUserSkins(IEnumerable<SkinDefinition> userSkins)
    {
        var merged = new List<SkinDefinition> { ClassicSkin };
        foreach (var skin in userSkins)
        {
            if (skin.IsBuiltIn || skin.Id.Equals(Classic, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            merged.RemoveAll(item => item.Id.Equals(skin.Id, StringComparison.OrdinalIgnoreCase));
            merged.Add(skin);
        }

        lock (Gate)
        {
            _registered = merged;
        }
    }

    public static bool IsSupported(string? skin) =>
        !string.IsNullOrWhiteSpace(skin) &&
        Registered.Any(item => item.Id.Equals(skin.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string? skin) =>
        string.IsNullOrWhiteSpace(skin) ? DefaultSkin : skin.Trim().ToLowerInvariant();

    public static SkinDefinition Resolve(string? skin)
    {
        var normalized = Normalize(skin);
        var match = Registered.FirstOrDefault(item => item.Id.Equals(normalized, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            throw new InvalidDataException($"Unsupported appearance skin: {skin}");
        }

        match.Tokens.Validate(match.Id);
        return match;
    }

    public static SkinDefinition ResolveOrDefault(string? skin)
    {
        try
        {
            return Resolve(skin);
        }
        catch (InvalidDataException)
        {
            return ClassicSkin;
        }
    }
}
