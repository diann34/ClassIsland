using System.ComponentModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace ClassIsland.Core.Controls;

public enum InfoBarSeverity
{
    Informational = 0,
    Success = 1,
    Warning = 2,
    Error = 3
}

public class InfoBarClosingEventArgs(CancelEventArgs? inner = null) : EventArgs
{
    public bool Cancel
    {
        get => inner?.Cancel ?? field;
        set
        {
            field = value;
            if (inner != null)
            {
                inner.Cancel = value;
            }
        }
    }
}

[PseudoClasses(":informational", ":success", ":warning", ":error", ":icon", ":closable", ":title", ":message", ":action", ":hidden")]
public class InfoBar : ContentControl
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsOpen));

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<InfoBar, string?>(nameof(Title));

    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<InfoBar, string?>(nameof(Message));

    public static readonly StyledProperty<InfoBarSeverity> SeverityProperty =
        AvaloniaProperty.Register<InfoBar, InfoBarSeverity>(nameof(Severity), InfoBarSeverity.Informational);

    public static readonly StyledProperty<bool> IsIconVisibleProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsIconVisible), true);

    public static readonly StyledProperty<bool> IsClosableProperty =
        AvaloniaProperty.Register<InfoBar, bool>(nameof(IsClosable), true);

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<InfoBar, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<object?> ActionButtonProperty =
        AvaloniaProperty.Register<InfoBar, object?>(nameof(ActionButton));

    public static readonly StyledProperty<ICommand?> CloseButtonCommandProperty =
        AvaloniaProperty.Register<InfoBar, ICommand?>(nameof(CloseButtonCommand));

    public static readonly StyledProperty<object?> CloseButtonCommandParameterProperty =
        AvaloniaProperty.Register<InfoBar, object?>(nameof(CloseButtonCommandParameter));

    private Button? _closeButton;

    public InfoBar()
    {
        UpdatePseudoClasses();
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public InfoBarSeverity Severity
    {
        get => GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    public bool IsIconVisible
    {
        get => GetValue(IsIconVisibleProperty);
        set => SetValue(IsIconVisibleProperty, value);
    }

    public bool IsClosable
    {
        get => GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public object? ActionButton
    {
        get => GetValue(ActionButtonProperty);
        set => SetValue(ActionButtonProperty, value);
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

    public event EventHandler<RoutedEventArgs>? CloseButtonClick;
    public event EventHandler<InfoBarClosingEventArgs>? Closing;
    public event EventHandler<EventArgs>? Closed;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_closeButton != null)
        {
            _closeButton.Click -= OnCloseButtonClicked;
        }

        base.OnApplyTemplate(e);
        _closeButton = e.NameScope.Find<Button>("PART_CloseButton");
        if (_closeButton != null)
        {
            _closeButton.Click += OnCloseButtonClicked;
        }

        UpdatePseudoClasses();
    }

    private void OnCloseButtonClicked(object? sender, RoutedEventArgs e)
    {
        CloseButtonClick?.Invoke(this, e);
        var closingArgs = new InfoBarClosingEventArgs();
        Closing?.Invoke(this, closingArgs);
        if (closingArgs.Cancel)
        {
            return;
        }

        if (CloseButtonCommand is { } cmd && cmd.CanExecute(CloseButtonCommandParameter))
        {
            cmd.Execute(CloseButtonCommandParameter);
        }

        SetCurrentValue(IsOpenProperty, false);
        Closed?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty ||
            change.Property == SeverityProperty ||
            change.Property == IsIconVisibleProperty ||
            change.Property == IsClosableProperty ||
            change.Property == TitleProperty ||
            change.Property == MessageProperty ||
            change.Property == ActionButtonProperty)
        {
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":hidden", !IsOpen);
        PseudoClasses.Set(":informational", Severity == InfoBarSeverity.Informational);
        PseudoClasses.Set(":success", Severity == InfoBarSeverity.Success);
        PseudoClasses.Set(":warning", Severity == InfoBarSeverity.Warning);
        PseudoClasses.Set(":error", Severity == InfoBarSeverity.Error);
        PseudoClasses.Set(":icon", IsIconVisible);
        PseudoClasses.Set(":closable", IsClosable);
        PseudoClasses.Set(":title", !string.IsNullOrEmpty(Title));
        PseudoClasses.Set(":message", !string.IsNullOrEmpty(Message));
        PseudoClasses.Set(":action", ActionButton != null);
    }
}

[PseudoClasses(":dot", ":value", ":icon")]
public class InfoBadge : TemplatedControl
{
    public static readonly StyledProperty<int> ValueProperty =
        AvaloniaProperty.Register<InfoBadge, int>(nameof(Value), -1);

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<InfoBadge, IconSource?>(nameof(IconSource));

    public InfoBadge()
    {
        UpdatePseudoClasses();
    }

    public int Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty || change.Property == IconSourceProperty)
        {
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        var hasIcon = IconSource != null;
        var hasValue = !hasIcon && Value >= 0;
        PseudoClasses.Set(":icon", hasIcon);
        PseudoClasses.Set(":value", hasValue);
        PseudoClasses.Set(":dot", !hasIcon && !hasValue);
    }
}
