using System.ComponentModel;
using System.Runtime.CompilerServices;
using YamlDotNet.Serialization;

namespace AnchorFeeds.Models;

public sealed class FeedGroupConfiguration : INotifyPropertyChanged
{
    public const string OtherKey = "other";

    private string _label = string.Empty;

    [YamlMember(Alias = "key")]
    public string Key { get; set; } = string.Empty;

    [YamlMember(Alias = "label")]
    public string Label
    {
        get => _label;
        set
        {
            if (_label != value)
            {
                _label = value;
                OnPropertyChanged();
            }
        }
    }

    [YamlMember(Alias = "notifications_enabled")]
    public bool NotificationsEnabled { get; set; } = true;

    [YamlMember(Alias = "include_in_ticker")]
    public bool IncludeInTicker { get; set; } = true;

    public event PropertyChangedEventHandler? PropertyChanged;

    public FeedGroupConfiguration Copy() => new()
    {
        Key = Key,
        Label = Label,
        NotificationsEnabled = NotificationsEnabled,
        IncludeInTicker = IncludeInTicker
    };

    public static List<FeedGroupConfiguration> CreateDefaults() =>
        FeedConfiguration.GroupOptions
            .Select(option => new FeedGroupConfiguration { Key = option.Value, Label = option.Label })
            .ToList();

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
