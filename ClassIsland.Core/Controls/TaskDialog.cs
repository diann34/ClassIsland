using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;

namespace ClassIsland.Core.Controls;

public enum TaskDialogStandardResult
{
    None = 0,
    OK = 1,
    Cancel = 2,
    Yes = 3,
    No = 4,
    Retry = 5,
    Close = 6
}

public enum TaskDialogFooterVisibility
{
    Never = 0,
    Auto = 1,
    Always = 2
}

public class TaskDialogButton : AvaloniaObject
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<TaskDialogButton, string?>(nameof(Text));

    public static readonly StyledProperty<object?> DialogResultProperty =
        AvaloniaProperty.Register<TaskDialogButton, object?>(nameof(DialogResult));

    public static readonly StyledProperty<bool> IsDefaultProperty =
        AvaloniaProperty.Register<TaskDialogButton, bool>(nameof(IsDefault));

    public static readonly StyledProperty<bool> IsEnabledProperty =
        AvaloniaProperty.Register<TaskDialogButton, bool>(nameof(IsEnabled), true);

    public TaskDialogButton()
    {
    }

    public TaskDialogButton(string text, object? dialogResult)
    {
        Text = text;
        DialogResult = dialogResult;
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public object? DialogResult
    {
        get => GetValue(DialogResultProperty);
        set => SetValue(DialogResultProperty, value);
    }

    public bool IsDefault
    {
        get => GetValue(IsDefaultProperty);
        set => SetValue(IsDefaultProperty, value);
    }

    public bool IsEnabled
    {
        get => GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    public event TypedEventHandler<TaskDialogButton, EventArgs>? Click;

    internal void RaiseClick() => Click?.Invoke(this, EventArgs.Empty);

    public static TaskDialogButton OKButton => new("确定", TaskDialogStandardResult.OK);
    public static TaskDialogButton CancelButton => new("取消", TaskDialogStandardResult.Cancel);
    public static TaskDialogButton YesButton => new("是", TaskDialogStandardResult.Yes);
    public static TaskDialogButton NoButton => new("否", TaskDialogStandardResult.No);
}

public class TaskDialogCommand : TaskDialogButton
{
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<TaskDialogCommand, string?>(nameof(Description));

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<TaskDialogCommand, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<bool> ClosesOnInvokedProperty =
        AvaloniaProperty.Register<TaskDialogCommand, bool>(nameof(ClosesOnInvoked), true);

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public bool ClosesOnInvoked
    {
        get => GetValue(ClosesOnInvokedProperty);
        set => SetValue(ClosesOnInvokedProperty, value);
    }
}

public class TaskDialog : ContentControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<TaskDialog, string?>(nameof(Title));

    public static readonly StyledProperty<string?> HeaderProperty =
        AvaloniaProperty.Register<TaskDialog, string?>(nameof(Header));

    public static readonly StyledProperty<string?> SubHeaderProperty =
        AvaloniaProperty.Register<TaskDialog, string?>(nameof(SubHeader));

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<TaskDialog, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<object?> FooterProperty =
        AvaloniaProperty.Register<TaskDialog, object?>(nameof(Footer));

    public static readonly StyledProperty<TaskDialogFooterVisibility> FooterVisibilityProperty =
        AvaloniaProperty.Register<TaskDialog, TaskDialogFooterVisibility>(nameof(FooterVisibility));

    public static readonly StyledProperty<bool> ShowProgressBarProperty =
        AvaloniaProperty.Register<TaskDialog, bool>(nameof(ShowProgressBar));

    private TaskCompletionSource<object?>? _tcs;
    private OverlayLayer? _hostLayer;
    private Control? _hostWrapper;
    private IDisposable? _boundsSub;
    private IInputElement? _previousFocus;

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string? SubHeader
    {
        get => GetValue(SubHeaderProperty);
        set => SetValue(SubHeaderProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public TaskDialogFooterVisibility FooterVisibility
    {
        get => GetValue(FooterVisibilityProperty);
        set => SetValue(FooterVisibilityProperty, value);
    }

    public bool ShowProgressBar
    {
        get => GetValue(ShowProgressBarProperty);
        set => SetValue(ShowProgressBarProperty, value);
    }

    public Visual? XamlRoot { get; set; }

    public IList<TaskDialogButton> Buttons { get; set; } = new AvaloniaList<TaskDialogButton>();

    public IList<TaskDialogCommand> Commands { get; set; } = new AvaloniaList<TaskDialogCommand>();

    private Border BuildDialogCard()
    {
        var bodyStack = new StackPanel { Spacing = 12 };

        var headerText = Header ?? Title;
        if (!string.IsNullOrEmpty(headerText) || IconSource != null)
        {
            var headerPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            if (IconSource != null)
            {
                headerPanel.Children.Add(new IconSourceElement
                {
                    IconSource = IconSource,
                    Width = 24,
                    Height = 24,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            if (!string.IsNullOrEmpty(headerText))
            {
                headerPanel.Children.Add(new TextBlock
                {
                    Text = headerText,
                    FontSize = 20,
                    FontWeight = FontWeight.SemiBold,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            bodyStack.Children.Add(headerPanel);
        }

        if (!string.IsNullOrEmpty(SubHeader))
        {
            bodyStack.Children.Add(new TextBlock
            {
                Text = SubHeader,
                FontSize = 15,
                FontWeight = FontWeight.Medium,
                TextWrapping = TextWrapping.Wrap
            });
        }

        if (Content is string contentStr)
        {
            bodyStack.Children.Add(new TextBlock
            {
                Text = contentStr,
                TextWrapping = TextWrapping.Wrap
            });
        }
        else if (Content != null)
        {
            bodyStack.Children.Add(new ContentPresenter
            {
                Content = Content,
                ContentTemplate = ContentTemplate
            });
        }

        if (ShowProgressBar)
        {
            bodyStack.Children.Add(new ProgressBar { IsIndeterminate = true });
        }

        if (Commands.Count > 0)
        {
            var cmdStack = new StackPanel { Spacing = 6 };
            foreach (var cmd in Commands)
            {
                var item = new SettingsExpanderItem
                {
                    Content = cmd.Text,
                    Description = cmd.Description,
                    IconSource = cmd.IconSource,
                    IsClickEnabled = true,
                    IsEnabled = cmd.IsEnabled
                };
                item.Click += (_, _) =>
                {
                    cmd.RaiseClick();
                    if (cmd.ClosesOnInvoked)
                    {
                        CloseWithResult(cmd.DialogResult);
                    }
                };
                cmdStack.Children.Add(item);
            }
            bodyStack.Children.Add(cmdStack);
        }

        if (Footer != null && FooterVisibility != TaskDialogFooterVisibility.Never)
        {
            bodyStack.Children.Add(new ContentPresenter { Content = Footer });
        }

        var buttonsPanel = new UniformGrid
        {
            Rows = 1,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var effectiveButtons = Buttons.Count > 0 ? Buttons : [TaskDialogButton.OKButton];
        foreach (var btnDef in effectiveButtons)
        {
            var btn = new Button
            {
                Content = btnDef.Text,
                IsEnabled = btnDef.IsEnabled,
                IsDefault = btnDef.IsDefault,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(4, 0)
            };
            if (btnDef.IsDefault)
            {
                btn.Classes.Add("accent");
            }
            btn.Click += (_, _) =>
            {
                btnDef.RaiseClick();
                CloseWithResult(btnDef.DialogResult);
            };
            buttonsPanel.Children.Add(btn);
        }

        var rootGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("*,Auto")
        };
        var contentScroll = new ScrollViewer
        {
            MaxHeight = 420,
            Padding = new Thickness(24, 24, 24, 20),
            Content = bodyStack
        };
        var footerBar = new Border
        {
            BorderThickness = new Thickness(0, 1, 0, 0),
            CornerRadius = new CornerRadius(0, 0, 8, 8),
            Padding = new Thickness(20, 16),
            Child = buttonsPanel
        };
        footerBar.Bind(Border.BackgroundProperty, new DynamicResourceExtension("SolidBackgroundFillColorSecondaryBrush"));
        footerBar.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("CardStrokeColorDefaultBrush"));
        Grid.SetRow(contentScroll, 0);
        Grid.SetRow(footerBar, 1);
        rootGrid.Children.Add(contentScroll);
        rootGrid.Children.Add(footerBar);

        var card = new Border
        {
            MinWidth = 340,
            MaxWidth = 520,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            BoxShadow = BoxShadows.Parse("0 16 32 0 #40000000"),
            Child = rootGrid
        };
        card.Bind(Border.BackgroundProperty, new DynamicResourceExtension("SolidBackgroundFillColorBaseBrush"));
        card.Bind(Border.BorderBrushProperty, new DynamicResourceExtension("SurfaceStrokeColorDefaultBrush"));
        return card;
    }

    public async Task<object?> ShowAsync(bool showHosted = true)
    {
        _tcs = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var topLevel = (XamlRoot != null ? TopLevel.GetTopLevel(XamlRoot) : null) ?? ContentDialog.ResolveDefaultTopLevel();
        OverlayLayer? layer = null;
        if (showHosted && topLevel is { IsVisible: true })
        {
            layer = OverlayLayer.GetOverlayLayer(topLevel);
            if (layer == null)
            {
                topLevel.ApplyTemplate();
                layer = OverlayLayer.GetOverlayLayer(topLevel);
            }
        }

        var card = BuildDialogCard();
        if (layer != null)
        {
            _hostLayer = layer;
            _previousFocus = topLevel?.FocusManager?.GetFocusedElement();
            var backdrop = new Border
            {
                Child = card,
                Focusable = true
            };
            backdrop.Bind(Border.BackgroundProperty, new DynamicResourceExtension("SmokeFillColorDefaultBrush"));
            KeyboardNavigation.SetTabNavigation(backdrop, KeyboardNavigationMode.Cycle);
            backdrop.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    CloseWithResult(TaskDialogStandardResult.Cancel);
                }
            };
            _boundsSub = layer.GetObservable(BoundsProperty).Subscribe(b =>
            {
                backdrop.Width = b.Width;
                backdrop.Height = b.Height;
            });
            _hostWrapper = backdrop;
            layer.Children.Add(backdrop);
            backdrop.Focus();
            return await _tcs.Task;
        }

        card.BoxShadow = default;
        card.BorderThickness = default;
        card.CornerRadius = default;
        card.MaxWidth = double.PositiveInfinity;
        var win = new MyWindow
        {
            Title = Title ?? Header ?? "ClassIsland",
            Content = card,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = topLevel is Window { IsVisible: true } ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            CanResize = false,
            ShowAsDialog = true
        };
        win.Closed += (_, _) =>
        {
            if (_hostWrapper == win)
            {
                CloseWithResult(TaskDialogStandardResult.None);
            }
        };
        _hostWrapper = win;
        if (topLevel is Window { IsVisible: true } ownerWin)
        {
            _ = win.ShowDialog(ownerWin);
        }
        else
        {
            win.Show();
        }

        return await _tcs.Task;
    }

    public void Hide(object? result = null) => CloseWithResult(result);

    private void CloseWithResult(object? result)
    {
        _boundsSub?.Dispose();
        _boundsSub = null;

        var host = _hostWrapper;
        _hostWrapper = null;
        if (_hostLayer != null && host is Border border)
        {
            border.Child = null;
            _hostLayer.Children.Remove(border);
        }
        else if (host is Window win)
        {
            win.Content = null;
            if (win.IsVisible)
            {
                win.Close();
            }
        }

        _hostLayer = null;
        _previousFocus?.Focus();
        _previousFocus = null;
        _tcs?.TrySetResult(result);
    }
}
