using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace ClassIsland.Core.Controls;

public enum TeachingTipPlacementMode
{
    Auto = 0,
    Top = 1,
    Bottom = 2,
    Left = 3,
    Right = 4,
    TopRight = 5,
    TopLeft = 6,
    BottomRight = 7,
    BottomLeft = 8,
    LeftTop = 9,
    LeftBottom = 10,
    RightTop = 11,
    RightBottom = 12,
    Center = 13
}

public enum TeachingTipHeroContentPlacementMode
{
    Auto = 0,
    Top = 1,
    Bottom = 2
}

public enum TeachingTipCloseReason
{
    CloseButton = 0,
    LightDismiss = 1,
    Programmatic = 2
}

public sealed class TeachingTipClosedEventArgs(TeachingTipCloseReason reason) : EventArgs
{
    public TeachingTipCloseReason Reason { get; } = reason;
}

public sealed class TeachingTipClosingEventArgs(TeachingTipCloseReason reason) : EventArgs
{
    public TeachingTipCloseReason Reason { get; } = reason;
    public bool Cancel { get; set; }
}

public sealed class TeachingTipTemplateSettings : AvaloniaObject
{
    public static readonly StyledProperty<IconElement?> IconElementProperty =
        AvaloniaProperty.Register<TeachingTipTemplateSettings, IconElement?>(nameof(IconElement));

    public IconElement? IconElement
    {
        get => GetValue(IconElementProperty);
        internal set => SetValue(IconElementProperty, value);
    }
}

[PseudoClasses(":open", ":icon", ":hero", ":footerClose")]
public class TeachingTip : ContentControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<TeachingTip, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<TeachingTip, string?>(nameof(Subtitle));

    public static readonly StyledProperty<Control?> TargetProperty =
        AvaloniaProperty.Register<TeachingTip, Control?>(nameof(Target));

    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<TeachingTip, bool>(nameof(IsOpen));

    public static readonly StyledProperty<TeachingTipPlacementMode> PreferredPlacementProperty =
        AvaloniaProperty.Register<TeachingTip, TeachingTipPlacementMode>(nameof(PreferredPlacement), TeachingTipPlacementMode.Auto);

    public static readonly StyledProperty<Control?> HeroContentProperty =
        AvaloniaProperty.Register<TeachingTip, Control?>(nameof(HeroContent));

    public static readonly StyledProperty<TeachingTipHeroContentPlacementMode> HeroContentPlacementProperty =
        AvaloniaProperty.Register<TeachingTip, TeachingTipHeroContentPlacementMode>(nameof(HeroContentPlacement), TeachingTipHeroContentPlacementMode.Auto);

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<TeachingTip, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<bool> IsLightDismissEnabledProperty =
        AvaloniaProperty.Register<TeachingTip, bool>(nameof(IsLightDismissEnabled));

    public static readonly StyledProperty<object?> ActionButtonContentProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(ActionButtonContent));

    public static readonly StyledProperty<ICommand?> ActionButtonCommandProperty =
        AvaloniaProperty.Register<TeachingTip, ICommand?>(nameof(ActionButtonCommand));

    public static readonly StyledProperty<object?> ActionButtonCommandParameterProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(ActionButtonCommandParameter));

    public static readonly StyledProperty<ControlTheme?> ActionButtonStyleProperty =
        AvaloniaProperty.Register<TeachingTip, ControlTheme?>(nameof(ActionButtonStyle));

    public static readonly StyledProperty<object?> CloseButtonContentProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(CloseButtonContent));

    public static readonly StyledProperty<ICommand?> CloseButtonCommandProperty =
        AvaloniaProperty.Register<TeachingTip, ICommand?>(nameof(CloseButtonCommand));

    public static readonly StyledProperty<object?> CloseButtonCommandParameterProperty =
        AvaloniaProperty.Register<TeachingTip, object?>(nameof(CloseButtonCommandParameter));

    public static readonly StyledProperty<ControlTheme?> CloseButtonStyleProperty =
        AvaloniaProperty.Register<TeachingTip, ControlTheme?>(nameof(CloseButtonStyle));

    private Border? _container;
    private TextBlock? _titleTextBlock;
    private TextBlock? _subtitleTextBlock;
    private Button? _actionButton;
    private Button? _closeButton;
    private Button? _alternateCloseButton;
    private Popup? _inlinePopup;
    private Border? _inlineHost;

    public TeachingTip()
    {
        LayoutUpdated += OnLayoutUpdated;
    }

    public TeachingTipTemplateSettings TemplateSettings { get; } = new();

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public Control? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public TeachingTipPlacementMode PreferredPlacement
    {
        get => GetValue(PreferredPlacementProperty);
        set => SetValue(PreferredPlacementProperty, value);
    }

    public Control? HeroContent
    {
        get => GetValue(HeroContentProperty);
        set => SetValue(HeroContentProperty, value);
    }

    public TeachingTipHeroContentPlacementMode HeroContentPlacement
    {
        get => GetValue(HeroContentPlacementProperty);
        set => SetValue(HeroContentPlacementProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public bool IsLightDismissEnabled
    {
        get => GetValue(IsLightDismissEnabledProperty);
        set => SetValue(IsLightDismissEnabledProperty, value);
    }

    public object? ActionButtonContent
    {
        get => GetValue(ActionButtonContentProperty);
        set => SetValue(ActionButtonContentProperty, value);
    }

    public ICommand? ActionButtonCommand
    {
        get => GetValue(ActionButtonCommandProperty);
        set => SetValue(ActionButtonCommandProperty, value);
    }

    public object? ActionButtonCommandParameter
    {
        get => GetValue(ActionButtonCommandParameterProperty);
        set => SetValue(ActionButtonCommandParameterProperty, value);
    }

    public ControlTheme? ActionButtonStyle
    {
        get => GetValue(ActionButtonStyleProperty);
        set => SetValue(ActionButtonStyleProperty, value);
    }

    public object? CloseButtonContent
    {
        get => GetValue(CloseButtonContentProperty);
        set => SetValue(CloseButtonContentProperty, value);
    }

    public ICommand? CloseButtonCommand
    {
        get => GetValue(CloseButtonCommandProperty);
        set => SetValue(CloseButtonCommandProperty, value);
    }

    public object? CloseButtonCommandParameter
    {
        get => GetValue(CloseButtonCommandParameterProperty);
        set => SetValue(CloseButtonCommandParameterProperty, value);
    }

    public ControlTheme? CloseButtonStyle
    {
        get => GetValue(CloseButtonStyleProperty);
        set => SetValue(CloseButtonStyleProperty, value);
    }

    public event TypedEventHandler<TeachingTip, EventArgs>? ActionButtonClick;
    public event TypedEventHandler<TeachingTip, EventArgs>? CloseButtonClick;
    public event TypedEventHandler<TeachingTip, TeachingTipClosingEventArgs>? Closing;
    public event TypedEventHandler<TeachingTip, TeachingTipClosedEventArgs>? Closed;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_actionButton != null) _actionButton.Click -= OnActionButtonClicked;
        if (_closeButton != null) _closeButton.Click -= OnCloseButtonClicked;
        if (_alternateCloseButton != null) _alternateCloseButton.Click -= OnAlternateCloseButtonClicked;

        base.OnApplyTemplate(e);

        _container = e.NameScope.Find<Border>("Container");
        _titleTextBlock = e.NameScope.Find<TextBlock>("TitleTextBlock");
        _subtitleTextBlock = e.NameScope.Find<TextBlock>("SubtitleTextBlock");
        _actionButton = e.NameScope.Find<Button>("ActionButton");
        _closeButton = e.NameScope.Find<Button>("CloseButton");
        _alternateCloseButton = e.NameScope.Find<Button>("AlternateCloseButton");

        if (_actionButton != null) _actionButton.Click += OnActionButtonClicked;
        if (_closeButton != null) _closeButton.Click += OnCloseButtonClicked;
        if (_alternateCloseButton != null) _alternateCloseButton.Click += OnAlternateCloseButtonClicked;

        UpdatePartsAndVisibility();
    }

    private void OnActionButtonClicked(object? sender, RoutedEventArgs e)
    {
        ActionButtonClick?.Invoke(this, EventArgs.Empty);
    }

    private void OnCloseButtonClicked(object? sender, RoutedEventArgs e)
    {
        CloseButtonClick?.Invoke(this, EventArgs.Empty);
        CloseInternal(TeachingTipCloseReason.CloseButton);
    }

    private void OnAlternateCloseButtonClicked(object? sender, RoutedEventArgs e)
    {
        CloseButtonClick?.Invoke(this, EventArgs.Empty);
        CloseInternal(TeachingTipCloseReason.CloseButton);
    }

    private void CloseInternal(TeachingTipCloseReason reason)
    {
        var closing = new TeachingTipClosingEventArgs(reason);
        Closing?.Invoke(this, closing);
        if (closing.Cancel)
        {
            return;
        }

        SetCurrentValue(IsOpenProperty, false);
        Closed?.Invoke(this, new TeachingTipClosedEventArgs(reason));
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconSourceProperty)
        {
            TemplateSettings.IconElement = change.GetNewValue<IconSource?>()?.CreateIconElement();
        }

        if (change.Property == IsOpenProperty ||
            change.Property == TitleProperty ||
            change.Property == SubtitleProperty ||
            change.Property == ActionButtonContentProperty ||
            change.Property == CloseButtonContentProperty ||
            change.Property == IconSourceProperty ||
            change.Property == HeroContentProperty ||
            change.Property == TargetProperty ||
            change.Property == PreferredPlacementProperty ||
            change.Property == IsLightDismissEnabledProperty)
        {
            UpdatePartsAndVisibility();
        }
    }

    private void UpdatePartsAndVisibility()
    {
        var hasFooterClose = CloseButtonContent != null;
        PseudoClasses.Set(":open", IsOpen);
        PseudoClasses.Set(":icon", IconSource != null);
        PseudoClasses.Set(":hero", HeroContent != null);
        PseudoClasses.Set(":footerClose", hasFooterClose);

        if (_titleTextBlock != null)
        {
            _titleTextBlock.IsVisible = !string.IsNullOrEmpty(Title);
        }
        if (_subtitleTextBlock != null)
        {
            _subtitleTextBlock.IsVisible = !string.IsNullOrEmpty(Subtitle);
        }
        if (_actionButton != null)
        {
            _actionButton.IsVisible = ActionButtonContent != null;
        }
        if (_closeButton != null)
        {
            _closeButton.IsVisible = hasFooterClose;
        }
        if (_alternateCloseButton != null)
        {
            _alternateCloseButton.IsVisible = !hasFooterClose && !IsLightDismissEnabled;
        }

        if (Parent is AdornerLayer || Design.IsDesignMode)
        {
            if (_container != null)
            {
                _container.IsVisible = IsOpen;
            }
            UpdateAdornerPlacement();
        }
        else
        {
            UpdateInlinePopup();
        }
    }

    private void UpdateInlinePopup()
    {
        if (VisualRoot == null)
        {
            return;
        }

        if (_container == null)
        {
            return;
        }

        _container.IsVisible = IsOpen;
        if (IsOpen)
        {
            if (_inlinePopup == null)
            {
                _inlineHost = new Border();
                _inlinePopup = new Popup
                {
                    WindowManagerAddShadowHint = false,
                    Child = _inlineHost
                };
                _inlinePopup.Closed += (_, _) =>
                {
                    if (IsOpen)
                    {
                        SetCurrentValue(IsOpenProperty, false);
                        Closed?.Invoke(this, new TeachingTipClosedEventArgs(TeachingTipCloseReason.LightDismiss));
                    }
                };
                ((ISetLogicalParent)_inlinePopup).SetParent(this);
            }

            if (_container.Parent is Panel parentPanel)
            {
                parentPanel.Children.Remove(_container);
            }
            if (_inlineHost != null && !ReferenceEquals(_inlineHost.Child, _container))
            {
                _inlineHost.Child = _container;
            }

            _inlinePopup.PlacementTarget = Target ?? this;
            _inlinePopup.Placement = MapPlacementMode(PreferredPlacement);
            _inlinePopup.IsLightDismissEnabled = IsLightDismissEnabled;
            _inlinePopup.IsOpen = true;
        }
        else if (_inlinePopup is { IsOpen: true })
        {
            _inlinePopup.IsOpen = false;
        }
    }

    private static PlacementMode MapPlacementMode(TeachingTipPlacementMode mode) => mode switch
    {
        TeachingTipPlacementMode.Top or TeachingTipPlacementMode.TopLeft or TeachingTipPlacementMode.TopRight => PlacementMode.Top,
        TeachingTipPlacementMode.Bottom or TeachingTipPlacementMode.BottomLeft or TeachingTipPlacementMode.BottomRight => PlacementMode.Bottom,
        TeachingTipPlacementMode.Left or TeachingTipPlacementMode.LeftTop or TeachingTipPlacementMode.LeftBottom => PlacementMode.Left,
        TeachingTipPlacementMode.Right or TeachingTipPlacementMode.RightTop or TeachingTipPlacementMode.RightBottom => PlacementMode.Right,
        TeachingTipPlacementMode.Center => PlacementMode.Center,
        _ => PlacementMode.Bottom
    };

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (IsOpen && Parent is AdornerLayer)
        {
            UpdateAdornerPlacement();
        }
    }

    private void UpdateAdornerPlacement()
    {
        if (_container == null || !IsOpen || Parent is not AdornerLayer layer)
        {
            return;
        }

        var tipSize = _container.Bounds.Size;
        var layerSize = layer.Bounds.Size;
        if (layerSize.Width <= 0 || layerSize.Height <= 0)
        {
            return;
        }

        double x;
        double y;
        if (Target != null && Target.IsAttachedToVisualTree() && Target.TransformToVisual(layer) is { } transform)
        {
            var targetRect = new Rect(Target.Bounds.Size).TransformToAABB(transform);
            var placement = PreferredPlacement;
            if (placement == TeachingTipPlacementMode.Auto)
            {
                if (targetRect.Bottom + tipSize.Height + 8 <= layerSize.Height)
                    placement = TeachingTipPlacementMode.Bottom;
                else if (targetRect.Top - tipSize.Height - 8 >= 0)
                    placement = TeachingTipPlacementMode.Top;
                else if (targetRect.Right + tipSize.Width + 8 <= layerSize.Width)
                    placement = TeachingTipPlacementMode.Right;
                else
                    placement = TeachingTipPlacementMode.Left;
            }

            switch (placement)
            {
                case TeachingTipPlacementMode.Top:
                case TeachingTipPlacementMode.TopLeft:
                case TeachingTipPlacementMode.TopRight:
                    x = targetRect.Center.X - tipSize.Width / 2;
                    y = targetRect.Top - tipSize.Height - 4;
                    break;
                case TeachingTipPlacementMode.Left:
                case TeachingTipPlacementMode.LeftTop:
                case TeachingTipPlacementMode.LeftBottom:
                    x = targetRect.Left - tipSize.Width - 4;
                    y = targetRect.Center.Y - tipSize.Height / 2;
                    break;
                case TeachingTipPlacementMode.Right:
                case TeachingTipPlacementMode.RightTop:
                case TeachingTipPlacementMode.RightBottom:
                    x = targetRect.Right + 4;
                    y = targetRect.Center.Y - tipSize.Height / 2;
                    break;
                case TeachingTipPlacementMode.Center:
                    x = targetRect.Center.X - tipSize.Width / 2;
                    y = targetRect.Center.Y - tipSize.Height / 2;
                    break;
                default:
                    x = targetRect.Center.X - tipSize.Width / 2;
                    y = targetRect.Bottom + 4;
                    break;
            }
        }
        else
        {
            x = (layerSize.Width - tipSize.Width) / 2;
            y = (layerSize.Height - tipSize.Height) / 2;
        }

        x = Math.Clamp(x, 8, Math.Max(8, layerSize.Width - tipSize.Width - 8));
        y = Math.Clamp(y, 8, Math.Max(8, layerSize.Height - tipSize.Height - 8));

        if (_container.RenderTransform is TranslateTransform tt)
        {
            tt.X = x;
            tt.Y = y;
        }
        else
        {
            _container.RenderTransform = new TranslateTransform(x, y);
        }
    }
}
