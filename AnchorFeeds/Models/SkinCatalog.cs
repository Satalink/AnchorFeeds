namespace AnchorFeeds.Models;

public static class SkinCatalog
{
    public const string Classic = "classic";
    public const string BroadcastStudio = "broadcast-studio";
    public const string ModernGlass = "modern-glass";
    public const string EditorialDesk = "editorial-desk";
    public const string DefaultSkin = Classic;

    public static SkinDefinition ClassicSkin { get; } = CreateBuiltIn(
        Classic,
        "Classic",
        "/Themes/Skins/Classic.xaml",
        new SkinTokens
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
            TitleBarHeight = 36,
            PlayerTitleFontSize = 24,
            ShowOnAirBadge = false,
            SidebarStyle = "standard",
            ListItemStyle = "row",
            WindowBevelWidth = 0,
            WindowBevelStrength = 0
        });

    public static SkinDefinition BroadcastStudioSkin { get; } = CreateBuiltIn(
        BroadcastStudio,
        "Broadcast Studio",
        "/Themes/Skins/BroadcastStudio.xaml",
        new SkinTokens
        {
            HeadlineFontFamily = "Segoe UI",
            HeadlineFontSize = 16,
            BodyFontFamily = "Segoe UI",
            BodyFontSize = 12,
            CardCornerRadius = 4,
            ButtonCornerRadius = 2,
            InputCornerRadius = 2,
            WindowCornerRadius = 0,
            ContentSpacing = 10,
            ControlSpacing = 6,
            BorderThickness = 1,
            CardElevation = "none",
            PlayerBarStyle = "broadcast",
            BackdropCapability = "none",
            TitleBarHeight = 30,
            PlayerTitleFontSize = 22,
            ShowOnAirBadge = true,
            SidebarStyle = "standard",
            ListItemStyle = "structured",
            WindowBevelWidth = 25,
            WindowBevelStrength = 0.88
        },
        ThemeCatalog.BroadcastStudioPalette);

    public static SkinDefinition ModernGlassSkin { get; } = CreateBuiltIn(
        ModernGlass,
        "Modern Glass",
        "/Themes/Skins/ModernGlass.xaml",
        new SkinTokens
        {
            HeadlineFontFamily = "Segoe UI",
            HeadlineFontSize = 20,
            BodyFontFamily = "Segoe UI",
            BodyFontSize = 13,
            CardCornerRadius = 16,
            ButtonCornerRadius = 16,
            InputCornerRadius = 8,
            WindowCornerRadius = 12,
            ContentSpacing = 18,
            ControlSpacing = 10,
            BorderThickness = 1,
            CardElevation = "subtle",
            PlayerBarStyle = "glass",
            BackdropCapability = "acrylic",
            TitleBarHeight = 40,
            PlayerTitleFontSize = 26,
            ShowOnAirBadge = false,
            SidebarStyle = "floating",
            ListItemStyle = "card",
            WindowTintOpacity = 0.18,
            PaneOpacity = 0.48,
            CardOpacity = 0.62,
            SelectedOpacity = 0.78,
            WindowBevelWidth = 25,
            WindowBevelStrength = 0.72
        },
        ThemeCatalog.ModernGlassPalette);

    public static SkinDefinition EditorialDeskSkin { get; } = CreateBuiltIn(
        EditorialDesk,
        "Editorial Desk",
        "/Themes/Skins/EditorialDesk.xaml",
        new SkinTokens
        {
            HeadlineFontFamily = "Georgia, Cambria, Times New Roman",
            HeadlineFontSize = 22,
            BodyFontFamily = "Segoe UI",
            BodyFontSize = 12,
            CardCornerRadius = 2,
            ButtonCornerRadius = 2,
            InputCornerRadius = 0,
            WindowCornerRadius = 0,
            ContentSpacing = 22,
            ControlSpacing = 8,
            BorderThickness = 1,
            CardElevation = "none",
            PlayerBarStyle = "editorial",
            BackdropCapability = "none",
            TitleBarHeight = 36,
            PlayerTitleFontSize = 28,
            ShowOnAirBadge = false,
            SidebarStyle = "contrast",
            ListItemStyle = "editorial",
            WindowBevelWidth = 25,
            WindowBevelStrength = 0.58
        },
        ThemeCatalog.EditorialDeskPalette);

    public static IReadOnlyList<SkinDefinition> BuiltInSkins { get; } =
        [ClassicSkin, BroadcastStudioSkin, ModernGlassSkin, EditorialDeskSkin];

    public static IReadOnlyList<string> BuiltInIds { get; } =
        [Classic, BroadcastStudio, ModernGlass, EditorialDesk];

    private static readonly object Gate = new();
    private static List<SkinDefinition> _registered = [.. BuiltInSkins];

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

    public static bool IsBuiltInId(string? skin) =>
        !string.IsNullOrWhiteSpace(skin) &&
        BuiltInIds.Contains(skin.Trim(), StringComparer.OrdinalIgnoreCase);

    public static void ReplaceUserSkins(IEnumerable<SkinDefinition> userSkins)
    {
        var merged = BuiltInSkins.ToList();
        foreach (var skin in userSkins)
        {
            if (skin.IsBuiltIn || IsBuiltInId(skin.Id))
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

    public static SkinDefinition? FindDefaultThemeSkin(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme))
        {
            return null;
        }

        return Registered.FirstOrDefault(skin =>
            skin.HasDefaultTheme &&
            skin.Id.Equals(theme.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static SkinDefinition CreateBuiltIn(
        string id,
        string displayName,
        string resourcePath,
        SkinTokens tokens,
        ThemeTokens? defaultTheme = null)
    {
        tokens.Validate(id);
        defaultTheme?.Validate(id);
        return new SkinDefinition
        {
            Id = id,
            DisplayName = displayName,
            ResourcePath = resourcePath,
            IsBuiltIn = true,
            Tokens = tokens,
            DefaultTheme = defaultTheme?.Clone()
        };
    }
}
