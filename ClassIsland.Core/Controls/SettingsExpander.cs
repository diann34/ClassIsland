using System.Collections.Specialized;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace ClassIsland.Core.Controls;

[PseudoClasses(":clickable", ":pressed", ":icon", ":description", ":footer", ":action-icon")]
public class SettingsExpanderItem : ContentControl
{
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<SettingsExpanderItem, string?>(nameof(Description));

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<SettingsExpanderItem, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<IconSource?> ActionIconSourceProperty =
        AvaloniaProperty.Register<SettingsExpanderItem, IconSource?>(nameof(ActionIconSource));

    public static readonly StyledProperty<object?> FooterProperty =
        AvaloniaProperty.Register<SettingsExpanderItem, object?>(nameof(Footer));

    public static readonly StyledProperty<IDataTemplate?> FooterTemplateProperty =
        AvaloniaProperty.Register<SettingsExpanderItem, IDataTemplate?>(nameof(FooterTemplate));

    public static readonly StyledProperty<bool> IsClickEnabledProperty =
        AvaloniaProperty.Register<SettingsExpanderItem, bool>(nameof(IsClickEnabled));

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<SettingsExpanderItem, ICommand?>(nameof(Command));

    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<SettingsExpanderItem, object?>(nameof(CommandParameter));

    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<SettingsExpanderItem, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    private bool _isPressed;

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

    public IconSource? ActionIconSource
    {
        get => GetValue(ActionIconSourceProperty);
        set => SetValue(ActionIconSourceProperty, value);
    }

    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public IDataTemplate? FooterTemplate
    {
        get => GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    public bool IsClickEnabled
    {
        get => GetValue(IsClickEnabledProperty);
        set => SetValue(IsClickEnabledProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsClickEnabledProperty)
        {
            var clickable = change.GetNewValue<bool>();
            PseudoClasses.Set(":clickable", clickable);
            Focusable = clickable;
        }
        else if (change.Property == IconSourceProperty)
        {
            PseudoClasses.Set(":icon", change.NewValue != null);
        }
        else if (change.Property == DescriptionProperty)
        {
            PseudoClasses.Set(":description", !string.IsNullOrEmpty(change.GetNewValue<string?>()));
        }
        else if (change.Property == FooterProperty || change.Property == FooterTemplateProperty)
        {
            PseudoClasses.Set(":footer", Footer != null || FooterTemplate != null);
        }
        else if (change.Property == ActionIconSourceProperty)
        {
            PseudoClasses.Set(":action-icon", change.NewValue != null);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!IsClickEnabled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _isPressed = true;
        PseudoClasses.Set(":pressed", true);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_isPressed)
        {
            return;
        }

        _isPressed = false;
        PseudoClasses.Set(":pressed", false);
        if (IsClickEnabled && e.InitialPressMouseButton == MouseButton.Left && Bounds.WithX(0).WithY(0).Contains(e.GetPosition(this)))
        {
            e.Handled = true;
            InvokeClick();
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPressed = false;
        PseudoClasses.Set(":pressed", false);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (IsClickEnabled && e.Key is Key.Enter or Key.Space)
        {
            e.Handled = true;
            InvokeClick();
        }
    }

    protected virtual void InvokeClick()
    {
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        if (Command is { } cmd && cmd.CanExecute(CommandParameter))
        {
            cmd.Execute(CommandParameter);
        }
    }
}

[PseudoClasses(":expanded", ":has-items", ":clickable", ":icon", ":description", ":footer", ":action-icon")]
public class SettingsExpander : HeaderedItemsControl
{
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<SettingsExpander, string?>(nameof(Description));

    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<SettingsExpander, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<IconSource?> ActionIconSourceProperty =
        AvaloniaProperty.Register<SettingsExpander, IconSource?>(nameof(ActionIconSource));

    public static readonly StyledProperty<object?> FooterProperty =
        AvaloniaProperty.Register<SettingsExpander, object?>(nameof(Footer));

    public static readonly StyledProperty<IDataTemplate?> FooterTemplateProperty =
        AvaloniaProperty.Register<SettingsExpander, IDataTemplate?>(nameof(FooterTemplate));

    public static readonly StyledProperty<bool> IsExpandedProperty =
        Expander.IsExpandedProperty.AddOwner<SettingsExpander>();

    public static readonly StyledProperty<bool> IsClickEnabledProperty =
        AvaloniaProperty.Register<SettingsExpander, bool>(nameof(IsClickEnabled));

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<SettingsExpander, ICommand?>(nameof(Command));

    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<SettingsExpander, object?>(nameof(CommandParameter));

    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<SettingsExpander, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    private SettingsExpanderItem? _headerHost;

    public SettingsExpander()
    {
        Items.CollectionChanged += ItemsOnCollectionChanged;
    }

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

    public IconSource? ActionIconSource
    {
        get => GetValue(ActionIconSourceProperty);
        set => SetValue(ActionIconSourceProperty, value);
    }

    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public IDataTemplate? FooterTemplate
    {
        get => GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool IsClickEnabled
    {
        get => GetValue(IsClickEnabledProperty);
        set => SetValue(IsClickEnabledProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    public event EventHandler<RoutedEventArgs>? Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return item is not SettingsExpanderItem;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey) =>
        new SettingsExpanderItem();

    private void ItemsOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdatePseudoClasses();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_headerHost != null)
        {
            _headerHost.Click -= HeaderHostOnClick;
        }

        base.OnApplyTemplate(e);
        _headerHost = e.NameScope.Find<SettingsExpanderItem>("PART_HeaderItem");
        if (_headerHost != null)
        {
            _headerHost.Click += HeaderHostOnClick;
        }

        UpdatePseudoClasses();
    }

    private void HeaderHostOnClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (ItemCount > 0)
        {
            SetCurrentValue(IsExpandedProperty, !IsExpanded);
        }
        else if (IsClickEnabled)
        {
            RaiseEvent(new RoutedEventArgs(ClickEvent, this));
            if (Command is { } cmd && cmd.CanExecute(CommandParameter))
            {
                cmd.Execute(CommandParameter);
            }
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsExpandedProperty ||
            change.Property == IsClickEnabledProperty ||
            change.Property == IconSourceProperty ||
            change.Property == DescriptionProperty ||
            change.Property == FooterProperty ||
            change.Property == FooterTemplateProperty ||
            change.Property == ActionIconSourceProperty ||
            change.Property == ItemCountProperty)
        {
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        var hasItems = ItemCount > 0;
        PseudoClasses.Set(":has-items", hasItems);
        PseudoClasses.Set(":expanded", hasItems && IsExpanded);
        PseudoClasses.Set(":clickable", IsClickEnabled && !hasItems);
        PseudoClasses.Set(":icon", IconSource != null);
        PseudoClasses.Set(":description", !string.IsNullOrEmpty(Description));
        PseudoClasses.Set(":footer", Footer != null || FooterTemplate != null);
        PseudoClasses.Set(":action-icon", ActionIconSource != null);
    }
}
