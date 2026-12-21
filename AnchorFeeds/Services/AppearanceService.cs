using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

public static class AppearanceService
{
    public static event EventHandler? AppearanceChanged;

    public static bool IsInitialized { get; private set; }

    public static void Apply(AppSettings settings)
    {
        UserSkinService.RefreshCatalog(settings.PortableMode);
        Apply(settings.AppearanceTheme, settings.AppearanceSkin, settings.GetActiveCustomTheme());
    }

    public static void Apply(string theme, string skin, ThemeTokens? customTheme = null)
    {
        var resolvedSkin = SkinCatalog.ResolveOrDefault(skin).Id;
        var resolvedTheme = ThemePicker.FallbackThemeForSkin(theme, resolvedSkin);
        ThemeService.Apply(resolvedTheme, customTheme, resolvedSkin);
        SkinService.Apply(resolvedSkin);
        AppearanceChanged?.Invoke(null, EventArgs.Empty);
        if (System.Windows.Application.Current is { } application)
        {
            foreach (System.Windows.Window window in application.Windows)
            {
                WindowBackdropService.Apply(window);
            }
        }

        IsInitialized = true;
    }
}
