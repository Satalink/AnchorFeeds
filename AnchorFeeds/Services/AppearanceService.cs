using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

public static class AppearanceService
{
    public static event EventHandler? AppearanceChanged;

    public static void Apply(AppSettings settings)
    {
        UserSkinService.RefreshCatalog(settings.PortableMode);
        Apply(settings.AppearanceTheme, settings.AppearanceSkin, settings.CustomTheme);
    }

    public static void Apply(string theme, string skin, ThemeTokens? customTheme = null)
    {
        ThemeService.Apply(theme, customTheme);
        SkinService.Apply(skin);
        AppearanceChanged?.Invoke(null, EventArgs.Empty);
        if (System.Windows.Application.Current is { } application)
        {
            foreach (System.Windows.Window window in application.Windows)
            {
                WindowBackdropService.Apply(window);
            }
        }
    }
}
