using Avalonia;
using Avalonia.Controls;

namespace ClassIsland.Core.Controls;

/// <summary>
/// Wraps arbitrary content inside an Avalonia <see cref="CommandBar"/>.
/// </summary>
public class CommandBarElementContainer : ContentControl, ICommandBarElement
{
    protected override Type StyleKeyOverride => typeof(ContentControl);

    public static readonly StyledProperty<bool> IsCompactProperty =
        CommandBarButton.IsCompactProperty.AddOwner<CommandBarElementContainer>();

    public bool IsCompact
    {
        get => GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    public static readonly StyledProperty<bool> IsInOverflowProperty =
        CommandBarButton.IsInOverflowProperty.AddOwner<CommandBarElementContainer>();

    public bool IsInOverflow
    {
        get => GetValue(IsInOverflowProperty);
        set => SetValue(IsInOverflowProperty, value);
    }
}
