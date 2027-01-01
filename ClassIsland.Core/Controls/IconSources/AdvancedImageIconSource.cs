using Avalonia;

namespace ClassIsland.Core.Controls.IconSources;

/// <summary>
/// 高级图像的图标源
/// </summary>
public class AdvancedImageIconSource : IconSource
{
    public static readonly StyledProperty<string> UriProperty = AvaloniaProperty.Register<AdvancedImageIconSource, string>(
        nameof(Uri));

    public string Uri
    {
        get => GetValue(UriProperty);
        set => SetValue(UriProperty, value);
    }

    protected override Avalonia.Controls.IconElement? CreateIconElementCore() =>
        new AdvancedImageIcon
        {
            IconSource = this
        };
}
