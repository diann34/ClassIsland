using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace ClassIsland.Core.Controls;

public enum NavigationViewPaneDisplayMode
{
    Auto = 0,
    Left = 1,
    Top = 2,
    LeftCompact = 3,
    LeftMinimal = 4
}

public sealed class NavigationViewSelectionChangedEventArgs(object? selectedItem, NavigationViewItemBase? container) : EventArgs
{
    public object? SelectedItem { get; } = selectedItem;
    public NavigationViewItemBase? SelectedItemContainer { get; } = container;
}

public sealed class NavigationViewItemInvokedEventArgs(object? invokedItem, NavigationViewItemBase? container) : EventArgs
{
    public object? InvokedItem { get; } = invokedItem;
    public NavigationViewItemBase? InvokedItemContainer { get; } = container;
}

public sealed class NavigationViewBackRequestedEventArgs : EventArgs;

public abstract class NavigationViewItemBase : ContentControl
{
    public static readonly StyledProperty<bool> IsSelectedProperty =
        SelectingItemsControl.IsSelectedProperty.AddOwner<NavigationViewItemBase>();

    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }
}

public class NavigationViewItemSeparator : NavigationViewItemBase;

public class NavigationViewItemHeader : NavigationViewItemBase;

[PseudoClasses(":selected", ":expanded", ":has-children", ":child-selected", ":compact", ":pressed")]
public class NavigationViewItem : NavigationViewItemBase
{
    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<NavigationViewItem, IconSource?>(nameof(IconSource));

    public static readonly StyledProperty<bool> IsExpandedProperty =
        AvaloniaProperty.Register<NavigationViewItem, bool>(nameof(IsExpanded));

    public static readonly StyledProperty<bool> IsChildSelectedProperty =
        AvaloniaProperty.Register<NavigationViewItem, bool>(nameof(IsChildSelected));

    public static readonly StyledProperty<bool> IsCompactProperty =
        AvaloniaProperty.Register<NavigationViewItem, bool>(nameof(IsCompact));

    private Border? _itemRoot;
    private bool _isPressed;

    public NavigationViewItem()
    {
        Focusable = true;
        var items = new AvaloniaList<object>();
        items.CollectionChanged += (_, _) => UpdatePseudoClasses();
        MenuItems = items;
    }

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    public bool IsChildSelected
    {
        get => GetValue(IsChildSelectedProperty);
        set => SetValue(IsChildSelectedProperty, value);
    }

    public bool IsCompact
    {
        get => GetValue(IsCompactProperty);
        set => SetValue(IsCompactProperty, value);
    }

    public IList<object> MenuItems { get; }

    internal event EventHandler<NavigationViewItem>? ItemTapped;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_itemRoot != null)
        {
            _itemRoot.PointerPressed -= ItemRootOnPointerPressed;
            _itemRoot.PointerReleased -= ItemRootOnPointerReleased;
            _itemRoot.PointerCaptureLost -= ItemRootOnPointerCaptureLost;
        }

        base.OnApplyTemplate(e);
        _itemRoot = e.NameScope.Find<Border>("PART_ItemRoot");
        if (_itemRoot != null)
        {
            _itemRoot.PointerPressed += ItemRootOnPointerPressed;
            _itemRoot.PointerReleased += ItemRootOnPointerReleased;
            _itemRoot.PointerCaptureLost += ItemRootOnPointerCaptureLost;
        }

        UpdatePseudoClasses();
    }

    private void ItemRootOnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(_itemRoot).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _isPressed = true;
        PseudoClasses.Set(":pressed", true);
        e.Handled = true;
    }

    private void ItemRootOnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_isPressed)
        {
            return;
        }

        _isPressed = false;
        PseudoClasses.Set(":pressed", false);
        if (_itemRoot != null && e.InitialPressMouseButton == MouseButton.Left &&
            _itemRoot.Bounds.WithX(0).WithY(0).Contains(e.GetPosition(_itemRoot)))
        {
            e.Handled = true;
            InvokeItem();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Source == this && e.Key is Key.Enter or Key.Space)
        {
            e.Handled = true;
            InvokeItem();
        }
    }

    private void InvokeItem()
    {
        if (MenuItems.Count > 0)
        {
            SetCurrentValue(IsExpandedProperty, IsCompact || !IsExpanded);
        }
        ItemTapped?.Invoke(this, this);
    }

    private void ItemRootOnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _isPressed = false;
        PseudoClasses.Set(":pressed", false);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsSelectedProperty ||
            change.Property == IsExpandedProperty ||
            change.Property == IsChildSelectedProperty ||
            change.Property == IsCompactProperty)
        {
            UpdatePseudoClasses();
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":selected", IsSelected);
        PseudoClasses.Set(":expanded", IsExpanded);
        PseudoClasses.Set(":has-children", MenuItems.Count > 0);
        PseudoClasses.Set(":child-selected", IsChildSelected);
        PseudoClasses.Set(":compact", IsCompact);
    }
}

[PseudoClasses(":minimal", ":compact", ":headercollapsed")]
public class NavigationView : HeaderedContentControl
{
    public static readonly StyledProperty<IList> MenuItemsProperty =
        AvaloniaProperty.Register<NavigationView, IList>(nameof(MenuItems));

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<NavigationView, object?>(nameof(SelectedItem));

    public static readonly StyledProperty<bool> IsPaneOpenProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsPaneOpen), true);

    public static readonly StyledProperty<double> OpenPaneLengthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(OpenPaneLength), 280.0);

    public static readonly StyledProperty<double> CompactPaneLengthProperty =
        AvaloniaProperty.Register<NavigationView, double>(nameof(CompactPaneLength), 48.0);

    public static readonly StyledProperty<NavigationViewPaneDisplayMode> PaneDisplayModeProperty =
        AvaloniaProperty.Register<NavigationView, NavigationViewPaneDisplayMode>(nameof(PaneDisplayMode), NavigationViewPaneDisplayMode.Auto);

    public static readonly StyledProperty<bool> IsPaneToggleButtonVisibleProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsPaneToggleButtonVisible), true);

    public static readonly StyledProperty<bool> IsSettingsVisibleProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(IsSettingsVisible), true);

    public static readonly StyledProperty<bool> AlwaysShowHeaderProperty =
        AvaloniaProperty.Register<NavigationView, bool>(nameof(AlwaysShowHeader), true);

    public static readonly StyledProperty<SplitViewDisplayMode> EffectiveSplitViewDisplayModeProperty =
        AvaloniaProperty.Register<NavigationView, SplitViewDisplayMode>(nameof(EffectiveSplitViewDisplayMode), SplitViewDisplayMode.Inline);

    private Button? _togglePaneButton;
    private readonly HashSet<NavigationViewItem> _hookedItems = [];
    private NavigationViewPaneDisplayMode _resolvedMode = NavigationViewPaneDisplayMode.Left;

    public NavigationView()
    {
        SetCurrentValue(MenuItemsProperty, new AvaloniaList<object>());
        SizeChanged += OnSizeChanged;
    }

    public IList MenuItems
    {
        get => GetValue(MenuItemsProperty);
        set => SetValue(MenuItemsProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public bool IsPaneOpen
    {
        get => GetValue(IsPaneOpenProperty);
        set => SetValue(IsPaneOpenProperty, value);
    }

    public double OpenPaneLength
    {
        get => GetValue(OpenPaneLengthProperty);
        set => SetValue(OpenPaneLengthProperty, value);
    }

    public double CompactPaneLength
    {
        get => GetValue(CompactPaneLengthProperty);
        set => SetValue(CompactPaneLengthProperty, value);
    }

    public NavigationViewPaneDisplayMode PaneDisplayMode
    {
        get => GetValue(PaneDisplayModeProperty);
        set => SetValue(PaneDisplayModeProperty, value);
    }

    public bool IsPaneToggleButtonVisible
    {
        get => GetValue(IsPaneToggleButtonVisibleProperty);
        set => SetValue(IsPaneToggleButtonVisibleProperty, value);
    }

    public bool IsSettingsVisible
    {
        get => GetValue(IsSettingsVisibleProperty);
        set => SetValue(IsSettingsVisibleProperty, value);
    }

    public bool AlwaysShowHeader
    {
        get => GetValue(AlwaysShowHeaderProperty);
        set => SetValue(AlwaysShowHeaderProperty, value);
    }

    public SplitViewDisplayMode EffectiveSplitViewDisplayMode
    {
        get => GetValue(EffectiveSplitViewDisplayModeProperty);
        private set => SetValue(EffectiveSplitViewDisplayModeProperty, value);
    }

    public event EventHandler<NavigationViewSelectionChangedEventArgs>? SelectionChanged;
    public event EventHandler<NavigationViewItemInvokedEventArgs>? ItemInvoked;
    public event EventHandler<NavigationViewBackRequestedEventArgs>? BackRequested;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_togglePaneButton != null)
        {
            _togglePaneButton.Click -= TogglePaneButtonOnClick;
        }

        base.OnApplyTemplate(e);
        _togglePaneButton = e.NameScope.Find<Button>("PART_PaneToggleButton");
        if (_togglePaneButton != null)
        {
            _togglePaneButton.Click += TogglePaneButtonOnClick;
        }

        RehookMenuItems();
        UpdateDisplayMode(Bounds.Width);
        SyncSelectionState();
    }

    private void TogglePaneButtonOnClick(object? sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsPaneOpenProperty, !IsPaneOpen);
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateDisplayMode(e.NewSize.Width);
    }

    private void UpdateDisplayMode(double width)
    {
        var mode = PaneDisplayMode;
        if (mode == NavigationViewPaneDisplayMode.Auto)
        {
            if (width <= 0 || width >= 1008)
                mode = NavigationViewPaneDisplayMode.Left;
            else if (width >= 641)
                mode = NavigationViewPaneDisplayMode.LeftCompact;
            else
                mode = NavigationViewPaneDisplayMode.LeftMinimal;
        }

        var prevMode = _resolvedMode;
        _resolvedMode = mode;

        switch (mode)
        {
            case NavigationViewPaneDisplayMode.LeftMinimal:
                EffectiveSplitViewDisplayMode = SplitViewDisplayMode.Overlay;
                if (prevMode != mode)
                {
                    SetCurrentValue(IsPaneOpenProperty, false);
                }
                break;
            case NavigationViewPaneDisplayMode.LeftCompact:
                EffectiveSplitViewDisplayMode = SplitViewDisplayMode.CompactOverlay;
                if (prevMode != mode)
                {
                    SetCurrentValue(IsPaneOpenProperty, false);
                }
                break;
            default:
                EffectiveSplitViewDisplayMode = SplitViewDisplayMode.CompactInline;
                if (prevMode != mode && PaneDisplayMode == NavigationViewPaneDisplayMode.Auto)
                {
                    SetCurrentValue(IsPaneOpenProperty, true);
                }
                break;
        }

        var isMinimal = mode == NavigationViewPaneDisplayMode.LeftMinimal;
        var isCompact = !IsPaneOpen && mode == NavigationViewPaneDisplayMode.LeftCompact;
        PseudoClasses.Set(":minimal", isMinimal);
        PseudoClasses.Set(":compact", isCompact);
        UpdateItemsCompactState(!IsPaneOpen && !isMinimal);
    }

    private void UpdateItemsCompactState(bool compact)
    {
        if (MenuItems == null)
        {
            return;
        }

        foreach (var obj in MenuItems)
        {
            if (obj is NavigationViewItem item)
            {
                item.IsCompact = compact;
            }
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == MenuItemsProperty)
        {
            if (change.OldValue is INotifyCollectionChanged oldList)
            {
                oldList.CollectionChanged -= MenuItemsOnCollectionChanged;
            }
            if (change.NewValue is INotifyCollectionChanged newList)
            {
                newList.CollectionChanged += MenuItemsOnCollectionChanged;
            }
            RehookMenuItems();
        }
        else if (change.Property == SelectedItemProperty)
        {
            SyncSelectionState();
            var selected = change.NewValue;
            SelectionChanged?.Invoke(this, new NavigationViewSelectionChangedEventArgs(selected, selected as NavigationViewItemBase));
        }
        else if (change.Property == PaneDisplayModeProperty || change.Property == IsPaneOpenProperty)
        {
            UpdateDisplayMode(Bounds.Width);
        }
        else if (change.Property == HeaderProperty || change.Property == AlwaysShowHeaderProperty)
        {
            PseudoClasses.Set(":headercollapsed", !AlwaysShowHeader && Header == null);
        }
    }

    private void MenuItemsOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RehookMenuItems();
        SyncSelectionState();
    }

    private void RehookMenuItems()
    {
        foreach (var old in _hookedItems)
        {
            old.ItemTapped -= OnNavItemTapped;
        }
        _hookedItems.Clear();

        if (MenuItems == null)
        {
            return;
        }

        foreach (var entry in MenuItems)
        {
            if (entry is NavigationViewItem item)
            {
                HookItemRecursive(item);
            }
        }

        UpdateItemsCompactState(!IsPaneOpen && _resolvedMode != NavigationViewPaneDisplayMode.LeftMinimal);
    }

    private void HookItemRecursive(NavigationViewItem item)
    {
        if (_hookedItems.Add(item))
        {
            item.ItemTapped += OnNavItemTapped;
        }
        foreach (var child in item.MenuItems.OfType<NavigationViewItem>())
        {
            HookItemRecursive(child);
        }
    }

    private void OnNavItemTapped(object? sender, NavigationViewItem invoked)
    {
        if (invoked.MenuItems.Count > 0 && (invoked.IsCompact || invoked.Tag == null))
        {
            SetCurrentValue(IsPaneOpenProperty, true);
            return;
        }

        SetCurrentValue(SelectedItemProperty, invoked);
        ItemInvoked?.Invoke(this, new NavigationViewItemInvokedEventArgs(invoked.Content, invoked));
        if (invoked.MenuItems.Count == 0 && IsPaneOpen &&
            _resolvedMode is NavigationViewPaneDisplayMode.LeftMinimal or NavigationViewPaneDisplayMode.LeftCompact)
        {
            SetCurrentValue(IsPaneOpenProperty, false);
        }
    }

    private void SyncSelectionState()
    {
        if (MenuItems == null)
        {
            return;
        }

        var selected = SelectedItem;
        foreach (var obj in MenuItems.OfType<NavigationViewItem>())
        {
            var directMatch = ReferenceEquals(obj, selected);
            var childMatch = false;
            foreach (var child in obj.MenuItems.OfType<NavigationViewItem>())
            {
                var isChildSel = ReferenceEquals(child, selected);
                child.IsSelected = isChildSel;
                if (isChildSel)
                {
                    childMatch = true;
                }
            }

            obj.IsSelected = directMatch;
            obj.IsChildSelected = childMatch;
        }
    }
}
