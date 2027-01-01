using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml.MarkupExtensions;

namespace ClassIsland.Core.Controls;

public delegate void TypedEventHandler<in TSender, in TResult>(TSender sender, TResult args);

public enum ContentDialogResult
{
    None = 0,
    Primary = 1,
    Secondary = 2
}

public enum ContentDialogButton
{
    None = 0,
    Primary = 1,
    Secondary = 2,
    Close = 3
}

public sealed class ContentDialogButtonClickDeferral(Action complete)
{
    private int _completed;

    public void Complete()
    {
        if (Interlocked.Exchange(ref _completed, 1) == 0)
        {
            complete();
        }
    }
}

public sealed class ContentDialogButtonClickEventArgs : EventArgs
{
    private TaskCompletionSource? _deferralTcs;

    public bool Cancel { get; set; }

    internal Task? DeferralTask => _deferralTcs?.Task;

    public ContentDialogButtonClickDeferral GetDeferral()
    {
        _deferralTcs ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        return new ContentDialogButtonClickDeferral(() => _deferralTcs.TrySetResult());
    }
}

public sealed class ContentDialogClosingEventArgs(ContentDialogResult result) : EventArgs
{
    public ContentDialogResult Result { get; } = result;
    public bool Cancel { get; set; }
}

public sealed class ContentDialogClosedEventArgs(ContentDialogResult result) : EventArgs
{
    public ContentDialogResult Result { get; } = result;
}

[PseudoClasses(":primary", ":secondary", ":close", ":fullsize")]
public class ContentDialog : ContentControl
{
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<ContentDialog, object?>(nameof(Title));

    public static readonly StyledProperty<IDataTemplate?> TitleTemplateProperty =
        AvaloniaProperty.Register<ContentDialog, IDataTemplate?>(nameof(TitleTemplate));

    public static readonly StyledProperty<string?> PrimaryButtonTextProperty =
        AvaloniaProperty.Register<ContentDialog, string?>(nameof(PrimaryButtonText));

    public static readonly StyledProperty<string?> SecondaryButtonTextProperty =
        AvaloniaProperty.Register<ContentDialog, string?>(nameof(SecondaryButtonText));

    public static readonly StyledProperty<string?> CloseButtonTextProperty =
        AvaloniaProperty.Register<ContentDialog, string?>(nameof(CloseButtonText));

    public static readonly StyledProperty<ICommand?> PrimaryButtonCommandProperty =
        AvaloniaProperty.Register<ContentDialog, ICommand?>(nameof(PrimaryButtonCommand));

    public static readonly StyledProperty<object?> PrimaryButtonCommandParameterProperty =
        AvaloniaProperty.Register<ContentDialog, object?>(nameof(PrimaryButtonCommandParameter));

    public static readonly StyledProperty<ICommand?> SecondaryButtonCommandProperty =
        AvaloniaProperty.Register<ContentDialog, ICommand?>(nameof(SecondaryButtonCommand));

    public static readonly StyledProperty<object?> SecondaryButtonCommandParameterProperty =
        AvaloniaProperty.Register<ContentDialog, object?>(nameof(SecondaryButtonCommandParameter));

    public static readonly StyledProperty<ICommand?> CloseButtonCommandProperty =
        AvaloniaProperty.Register<ContentDialog, ICommand?>(nameof(CloseButtonCommand));

    public static readonly StyledProperty<object?> CloseButtonCommandParameterProperty =
        AvaloniaProperty.Register<ContentDialog, object?>(nameof(CloseButtonCommandParameter));

    public static readonly StyledProperty<bool> IsPrimaryButtonEnabledProperty =
        AvaloniaProperty.Register<ContentDialog, bool>(nameof(IsPrimaryButtonEnabled), true);

    public static readonly StyledProperty<bool> IsSecondaryButtonEnabledProperty =
        AvaloniaProperty.Register<ContentDialog, bool>(nameof(IsSecondaryButtonEnabled), true);

    public static readonly StyledProperty<ContentDialogButton> DefaultButtonProperty =
        AvaloniaProperty.Register<ContentDialog, ContentDialogButton>(nameof(DefaultButton), ContentDialogButton.None);

    public static readonly StyledProperty<bool> FullSizeDesiredProperty =
        AvaloniaProperty.Register<ContentDialog, bool>(nameof(FullSizeDesired));

    private Button? _primaryButton;
    private Button? _secondaryButton;
    private Button? _closeButton;
    private TaskCompletionSource<ContentDialogResult>? _tcs;
    private OverlayLayer? _hostLayer;
    private Control? _hostWrapper;
    private IDisposable? _boundsSub;
    private IInputElement? _previousFocus;

    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public IDataTemplate? TitleTemplate
    {
        get => GetValue(TitleTemplateProperty);
        set => SetValue(TitleTemplateProperty, value);
    }

    public string? PrimaryButtonText
    {
        get => GetValue(PrimaryButtonTextProperty);
        set => SetValue(PrimaryButtonTextProperty, value);
    }

    public string? SecondaryButtonText
    {
        get => GetValue(SecondaryButtonTextProperty);
        set => SetValue(SecondaryButtonTextProperty, value);
    }

    public string? CloseButtonText
    {
        get => GetValue(CloseButtonTextProperty);
        set => SetValue(CloseButtonTextProperty, value);
    }

    public ICommand? PrimaryButtonCommand
    {
        get => GetValue(PrimaryButtonCommandProperty);
        set => SetValue(PrimaryButtonCommandProperty, value);
    }

    public object? PrimaryButtonCommandParameter
    {
        get => GetValue(PrimaryButtonCommandParameterProperty);
        set => SetValue(PrimaryButtonCommandParameterProperty, value);
    }

    public ICommand? SecondaryButtonCommand
    {
        get => GetValue(SecondaryButtonCommandProperty);
        set => SetValue(SecondaryButtonCommandProperty, value);
    }

    public object? SecondaryButtonCommandParameter
    {
        get => GetValue(SecondaryButtonCommandParameterProperty);
        set => SetValue(SecondaryButtonCommandParameterProperty, value);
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

    public bool IsPrimaryButtonEnabled
    {
        get => GetValue(IsPrimaryButtonEnabledProperty);
        set => SetValue(IsPrimaryButtonEnabledProperty, value);
    }

    public bool IsSecondaryButtonEnabled
    {
        get => GetValue(IsSecondaryButtonEnabledProperty);
        set => SetValue(IsSecondaryButtonEnabledProperty, value);
    }

    public ContentDialogButton DefaultButton
    {
        get => GetValue(DefaultButtonProperty);
        set => SetValue(DefaultButtonProperty, value);
    }

    public bool FullSizeDesired
    {
        get => GetValue(FullSizeDesiredProperty);
        set => SetValue(FullSizeDesiredProperty, value);
    }

    public event TypedEventHandler<ContentDialog, EventArgs>? Opened;
    public event TypedEventHandler<ContentDialog, ContentDialogClosingEventArgs>? Closing;
    public event TypedEventHandler<ContentDialog, ContentDialogClosedEventArgs>? Closed;
    public event TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? PrimaryButtonClick;
    public event TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? SecondaryButtonClick;
    public event TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? CloseButtonClick;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_primaryButton != null) _primaryButton.Click -= OnPrimaryClicked;
        if (_secondaryButton != null) _secondaryButton.Click -= OnSecondaryClicked;
        if (_closeButton != null) _closeButton.Click -= OnCloseClicked;

        base.OnApplyTemplate(e);

        _primaryButton = e.NameScope.Find<Button>("PART_PrimaryButton");
        _secondaryButton = e.NameScope.Find<Button>("PART_SecondaryButton");
        _closeButton = e.NameScope.Find<Button>("PART_CloseButton");

        if (_primaryButton != null) _primaryButton.Click += OnPrimaryClicked;
        if (_secondaryButton != null) _secondaryButton.Click += OnSecondaryClicked;
        if (_closeButton != null) _closeButton.Click += OnCloseClicked;

        UpdateButtonsState();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PrimaryButtonTextProperty ||
            change.Property == SecondaryButtonTextProperty ||
            change.Property == CloseButtonTextProperty ||
            change.Property == DefaultButtonProperty ||
            change.Property == FullSizeDesiredProperty)
        {
            UpdateButtonsState();
        }
    }

    private void UpdateButtonsState()
    {
        var hasPrimary = !string.IsNullOrEmpty(PrimaryButtonText);
        var hasSecondary = !string.IsNullOrEmpty(SecondaryButtonText);
        var hasClose = !string.IsNullOrEmpty(CloseButtonText);
        PseudoClasses.Set(":primary", hasPrimary);
        PseudoClasses.Set(":secondary", hasSecondary);
        PseudoClasses.Set(":close", hasClose);
        PseudoClasses.Set(":fullsize", FullSizeDesired);

        if (_primaryButton != null)
        {
            _primaryButton.Classes.Set("accent", DefaultButton == ContentDialogButton.Primary);
        }
        if (_secondaryButton != null)
        {
            _secondaryButton.Classes.Set("accent", DefaultButton == ContentDialogButton.Secondary);
        }
        if (_closeButton != null)
        {
            _closeButton.Classes.Set("accent", DefaultButton == ContentDialogButton.Close);
        }
    }

    private async void OnPrimaryClicked(object? sender, RoutedEventArgs e) =>
        await HandleButtonClickAsync(ContentDialogResult.Primary, PrimaryButtonClick, PrimaryButtonCommand, PrimaryButtonCommandParameter);

    private async void OnSecondaryClicked(object? sender, RoutedEventArgs e) =>
        await HandleButtonClickAsync(ContentDialogResult.Secondary, SecondaryButtonClick, SecondaryButtonCommand, SecondaryButtonCommandParameter);

    private async void OnCloseClicked(object? sender, RoutedEventArgs e) =>
        await HandleButtonClickAsync(ContentDialogResult.None, CloseButtonClick, CloseButtonCommand, CloseButtonCommandParameter);

    private async Task HandleButtonClickAsync(
        ContentDialogResult result,
        TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>? handler,
        ICommand? command,
        object? parameter)
    {
        if (handler != null)
        {
            var args = new ContentDialogButtonClickEventArgs();
            handler(this, args);
            if (args.DeferralTask != null)
            {
                await args.DeferralTask;
            }
            if (args.Cancel)
            {
                return;
            }
        }

        if (command != null && command.CanExecute(parameter))
        {
            command.Execute(parameter);
        }

        Hide(result);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            OnCloseClicked(this, new RoutedEventArgs());
        }
        else if (e.Key == Key.Enter && e.Source is not TextBox { AcceptsReturn: true })
        {
            switch (DefaultButton)
            {
                case ContentDialogButton.Primary when !string.IsNullOrEmpty(PrimaryButtonText) && IsPrimaryButtonEnabled:
                    e.Handled = true;
                    OnPrimaryClicked(this, new RoutedEventArgs());
                    break;
                case ContentDialogButton.Secondary when !string.IsNullOrEmpty(SecondaryButtonText) && IsSecondaryButtonEnabled:
                    e.Handled = true;
                    OnSecondaryClicked(this, new RoutedEventArgs());
                    break;
                case ContentDialogButton.Close when !string.IsNullOrEmpty(CloseButtonText):
                    e.Handled = true;
                    OnCloseClicked(this, new RoutedEventArgs());
                    break;
            }
        }
    }

    public async Task<ContentDialogResult> ShowAsync(TopLevel? topLevel = null)
    {
        topLevel ??= ResolveDefaultTopLevel();
        if (topLevel == null)
        {
            throw new InvalidOperationException("No TopLevel available to host ContentDialog.");
        }

        var layer = OverlayLayer.GetOverlayLayer(topLevel);
        if (layer == null)
        {
            topLevel.ApplyTemplate();
            layer = OverlayLayer.GetOverlayLayer(topLevel);
        }

        if (layer == null)
        {
            return await ShowFallbackWindowAsync(topLevel as Window);
        }

        _previousFocus = topLevel.FocusManager?.GetFocusedElement();
        _tcs = new TaskCompletionSource<ContentDialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _hostLayer = layer;

        var backdrop = new Border
        {
            Child = this,
            Focusable = true
        };
        backdrop.Bind(Border.BackgroundProperty, new DynamicResourceExtension("SmokeFillColorDefaultBrush"));
        KeyboardNavigation.SetTabNavigation(backdrop, KeyboardNavigationMode.Cycle);
        _boundsSub = layer.GetObservable(BoundsProperty).Subscribe(b =>
        {
            backdrop.Width = b.Width;
            backdrop.Height = b.Height;
        });
        _hostWrapper = backdrop;
        UpdateButtonsState();
        layer.Children.Add(backdrop);
        Opened?.Invoke(this, EventArgs.Empty);
        Focus();

        return await _tcs.Task;
    }

    private async Task<ContentDialogResult> ShowFallbackWindowAsync(Window? owner)
    {
        _tcs = new TaskCompletionSource<ContentDialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var win = new MyWindow
        {
            Title = Title?.ToString() ?? "ClassIsland",
            Content = this,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            CanResize = false,
            ShowAsDialog = true
        };
        win.Closing += (_, e) =>
        {
            if (_hostWrapper == win)
            {
                var args = new ContentDialogClosingEventArgs(ContentDialogResult.None);
                Closing?.Invoke(this, args);
                e.Cancel |= args.Cancel;
            }
        };
        win.Closed += (_, _) =>
        {
            if (_hostWrapper == win)
            {
                CompleteClose(ContentDialogResult.None);
            }
        };
        _hostWrapper = win;
        UpdateButtonsState();
        if (owner != null && owner.IsVisible)
        {
            _ = win.ShowDialog(owner);
        }
        else
        {
            win.Show();
        }
        Opened?.Invoke(this, EventArgs.Empty);
        return await _tcs.Task;
    }

    public void Hide(ContentDialogResult result = ContentDialogResult.None)
    {
        if (_hostWrapper == null)
        {
            return;
        }

        var closingArgs = new ContentDialogClosingEventArgs(result);
        Closing?.Invoke(this, closingArgs);
        if (closingArgs.Cancel)
        {
            return;
        }

        CompleteClose(result);
    }

    private void CompleteClose(ContentDialogResult result)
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
        Closed?.Invoke(this, new ContentDialogClosedEventArgs(result));
    }

    internal static TopLevel? ResolveDefaultTopLevel()
    {
        switch (Application.Current?.ApplicationLifetime)
        {
            case IClassicDesktopStyleApplicationLifetime desktop:
                return desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow ?? desktop.Windows.FirstOrDefault();
            case ISingleViewApplicationLifetime singleView:
                return TopLevel.GetTopLevel(singleView.MainView);
            default:
                return null;
        }
    }
}
