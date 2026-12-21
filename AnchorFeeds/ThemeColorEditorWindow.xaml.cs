using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using AnchorFeeds.Controls;
using AnchorFeeds.Models;
using AnchorFeeds.Services;

namespace AnchorFeeds;

public partial class ThemeColorEditorWindow : Window
{
    private readonly ThemePaletteEditor _editor;
    private readonly IReadOnlyList<NamedTheme> _namedThemes;
    private readonly string? _originalName;

    public ThemeColorEditorWindow(ThemeTokens palette, IReadOnlyList<NamedTheme> namedThemes, string? selectedName)
    {
        InitializeComponent();
        FramelessWindow.Attach(this);
        LocalizationService.Apply(this);
        _editor = new ThemePaletteEditor(palette);
        _namedThemes = namedThemes;
        _originalName = selectedName;
        ThemeNameTextBox.Text = selectedName ?? string.Empty;
        ColorsItems.ItemsSource = _editor.Entries;
    }

    public ThemeTokens? UpdatedPalette { get; private set; }
    public string? ThemeName { get; private set; }

    private void PickColorButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ThemeColorEntry entry })
            return;

        if (!ThemeTokens.IsHexColor(entry.Value))
        {
            AppMessageDialog.Show(this, "Enter a valid hex color before opening the picker.",
                "Invalid color", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var color = (Color)ColorConverter.ConvertFromString(entry.Value.Trim());
        using var picker = new System.Windows.Forms.ColorDialog
        {
            Color = System.Drawing.Color.FromArgb(color.R, color.G, color.B),
            FullOpen = true
        };
        if (picker.ShowDialog(new WindowHandle(new WindowInteropHelper(this).Handle)) == System.Windows.Forms.DialogResult.OK)
        {
            entry.Value = $"#{color.A:X2}{picker.Color.R:X2}{picker.Color.G:X2}{picker.Color.B:X2}";
        }
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var palette = _editor.CreatePalette();
            var name = ThemeNameTextBox.Text.Trim();
            var existing = _namedThemes.FirstOrDefault(theme =>
                theme.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (existing is not null &&
                !existing.Name.Equals(_originalName, StringComparison.OrdinalIgnoreCase) &&
                AppMessageDialog.Show(this, $"Replace the saved theme '{existing.Name}'?",
                    "Replace theme", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                return;
            }

            ThemeName = name.Length == 0 ? null : name;
            UpdatedPalette = palette;
            DialogResult = true;
        }
        catch (InvalidDataException ex)
        {
            AppMessageDialog.Show(this, ex.Message, "Invalid color", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private sealed class WindowHandle(IntPtr handle) : System.Windows.Forms.IWin32Window
    {
        public IntPtr Handle { get; } = handle;
    }
}

public sealed class ThemeColorBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string text && ThemeTokens.IsHexColor(text)
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(text.Trim()))
            : Brushes.Transparent;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
