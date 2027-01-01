using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using ClassIsland.Core.Assists;
using ClassIsland.Core.Icons;

namespace ClassIsland.Core.Controls;

/// <summary>
/// A text editing command bar flyout that presents its commands horizontally in touch mode.
/// </summary>
public class TouchTextCommandBarFlyout : PopupFlyoutBase
{
    private const double TextAnchorMargin = 8;
    private readonly CommandBar _commandBar;
    private Dictionary<TextControlButtons, ICommandBarElement>? _buttons;
    private WeakReference<Control>? _targetLocal;

    public TouchTextCommandBarFlyout()
    {
        _commandBar = new CommandBar
        {
            DefaultLabelPosition = CommandBarDefaultLabelPosition.Collapsed,
            IsDynamicOverflowEnabled = false
        };
        Opening += (_, _) => UpdateButtons();
        Opened += (_, _) => OnFlyoutOpened();
    }

    public IList<ICommandBarElement> PrimaryCommands => _commandBar.PrimaryCommands;

    public IList<ICommandBarElement> SecondaryCommands => _commandBar.SecondaryCommands;

    protected override Control CreatePresenter() =>
        new FlyoutPresenter
        {
            Padding = new Thickness(2),
            Content = _commandBar
        };

    private void OnFlyoutOpened()
    {
        if (Target != null)
        {
            _targetLocal = new WeakReference<Control>(Target);
        }

        var isStandard = ShowMode == FlyoutShowMode.Standard;
        if ((PrimaryCommands.Count == 0 && SecondaryCommands.Count == 0) ||
            (PrimaryCommands.Count == 0 && !_commandBar.IsOpen && !isStandard))
        {
            Hide();
            return;
        }

        _commandBar.IsOpen = false;
    }

    private void UpdateButtons()
    {
        PrimaryCommands.Clear();
        SecondaryCommands.Clear();

        var buttonsToAdd = GetButtonsToAdd();

        void AddIfPresent(TextControlButtons buttonType, IList<ICommandBarElement> list)
        {
            if ((buttonsToAdd & buttonType) != TextControlButtons.None)
            {
                list.Add(GetButton(buttonType));
            }
        }

        AddIfPresent(TextControlButtons.Cut, PrimaryCommands);
        AddIfPresent(TextControlButtons.Copy, PrimaryCommands);
        AddIfPresent(TextControlButtons.Paste, PrimaryCommands);

        AddIfPresent(TextControlButtons.Undo, SecondaryCommands);
        AddIfPresent(TextControlButtons.Redo, SecondaryCommands);
        AddIfPresent(TextControlButtons.SelectAll, SecondaryCommands);
    }

    private TextControlButtons GetButtonsToAdd()
    {
        return Target switch
        {
            TextBox tb when tb.PasswordChar != default => GetPasswordBoxButtonsToAdd(tb),
            TextBox tb => GetTextBoxButtonsToAdd(tb),
            TextBlock txt => GetTextBlockButtonsToAdd(txt),
            _ => TextControlButtons.None
        };
    }

    private static TextControlButtons GetTextBoxButtonsToAdd(TextBox textBox)
    {
        var toAdd = TextControlButtons.None;
        var selLength = Math.Abs(textBox.SelectionEnd - textBox.SelectionStart);
        if (!textBox.IsReadOnly)
        {
            if (selLength > 0) toAdd |= TextControlButtons.Cut;
            if (textBox.CanPaste) toAdd |= TextControlButtons.Paste;
            if (textBox.CanUndo) toAdd |= TextControlButtons.Undo;
            if (textBox.CanRedo) toAdd |= TextControlButtons.Redo;
        }

        if (selLength > 0) toAdd |= TextControlButtons.Copy;
        if (!string.IsNullOrEmpty(textBox.Text)) toAdd |= TextControlButtons.SelectAll;
        return toAdd;
    }

    private static TextControlButtons GetTextBlockButtonsToAdd(TextBlock tb)
    {
        var toAdd = TextControlButtons.None;
        if (tb is SelectableTextBlock stb)
        {
            var selLength = Math.Abs(stb.SelectionEnd - stb.SelectionStart);
            if (selLength > 0) toAdd |= TextControlButtons.Copy;
            if (!string.IsNullOrEmpty(stb.Text)) toAdd |= TextControlButtons.SelectAll;
        }
        else
        {
            toAdd |= TextControlButtons.Copy;
        }
        return toAdd;
    }

    private static TextControlButtons GetPasswordBoxButtonsToAdd(TextBox textBox)
    {
        var toAdd = TextControlButtons.None;
        if (textBox.CanPaste) toAdd |= TextControlButtons.Paste;
        if (!string.IsNullOrEmpty(textBox.Text)) toAdd |= TextControlButtons.SelectAll;
        return toAdd;
    }

    private bool IsButtonInPrimaryCommands(TextControlButtons button) =>
        PrimaryCommands.Contains(GetButton(button));

    private void ExecuteCutCommand()
    {
        if (_targetLocal != null && _targetLocal.TryGetTarget(out var target) && target is TextBox tb)
        {
            try { tb.Cut(); } catch { /* ignore clipboard failure */ }
            if (IsButtonInPrimaryCommands(TextControlButtons.Cut)) UpdateButtons();
        }
        Hide();
    }

    private async void ExecuteCopyCommand()
    {
        if (_targetLocal != null && _targetLocal.TryGetTarget(out var target))
        {
            try
            {
                if (target is TextBox tb) tb.Copy();
                else if (target is SelectableTextBlock stb) stb.Copy();
                else if (target is TextBlock txtB && TopLevel.GetTopLevel(target)?.Clipboard is { } cb)
                    await cb.SetTextAsync(txtB.Text);
            }
            catch { /* ignore clipboard failure */ }
            if (IsButtonInPrimaryCommands(TextControlButtons.Copy)) UpdateButtons();
        }
        Hide();
    }

    private async void ExecutePasteCommand()
    {
        if (_targetLocal != null && _targetLocal.TryGetTarget(out var target))
        {
            try
            {
                if (target is TextBox tb) tb.Paste();
                else if (target is TextBlock txtB && TopLevel.GetTopLevel(target)?.Clipboard is { } cb)
                {
                    var txt = await cb.TryGetTextAsync();
                    if (txt != null) txtB.Text = txt;
                }
            }
            catch { /* ignore clipboard failure */ }
            if (IsButtonInPrimaryCommands(TextControlButtons.Paste)) UpdateButtons();
        }
        Hide();
    }

    private void ExecuteUndoCommand()
    {
        if (_targetLocal != null && _targetLocal.TryGetTarget(out var target) && target is TextBox tb)
        {
            tb.Undo();
            if (IsButtonInPrimaryCommands(TextControlButtons.Undo)) UpdateButtons();
        }
    }

    private void ExecuteRedoCommand()
    {
        if (_targetLocal != null && _targetLocal.TryGetTarget(out var target) && target is TextBox tb)
        {
            tb.Redo();
            if (IsButtonInPrimaryCommands(TextControlButtons.Redo)) UpdateButtons();
        }
    }

    private void ExecuteSelectAllCommand()
    {
        if (_targetLocal != null && _targetLocal.TryGetTarget(out var target))
        {
            if (target is TextBox tb) tb.SelectAll();
            else if (target is SelectableTextBlock stb) stb.SelectAll();
            if (IsButtonInPrimaryCommands(TextControlButtons.SelectAll)) UpdateButtons();
        }
    }

    private ICommandBarElement GetButton(TextControlButtons type)
    {
        _buttons ??= new Dictionary<TextControlButtons, ICommandBarElement>();
        if (_buttons.TryGetValue(type, out var existing))
        {
            return existing;
        }

        CommandBarButton Make(string label, string glyph, Action action)
        {
            var btn = new CommandBarButton
            {
                Label = label,
                Icon = new FluentIcon(glyph),
                IsCompact = true
            };
            ToolTip.SetTip(btn, label);
            btn.Click += (_, _) => action();
            return btn;
        }

        var created = type switch
        {
            TextControlButtons.Cut => Make("剪切", FluentIcons.CutRegular, ExecuteCutCommand),
            TextControlButtons.Copy => Make("复制", FluentIcons.CopyRegular, ExecuteCopyCommand),
            TextControlButtons.Paste => Make("粘贴", FluentIcons.ClipboardPasteRegular, ExecutePasteCommand),
            TextControlButtons.Undo => Make("撤销", FluentIcons.ArrowUndoRegular, ExecuteUndoCommand),
            TextControlButtons.Redo => Make("重做", FluentIcons.ArrowRedoRegular, ExecuteRedoCommand),
            TextControlButtons.SelectAll => Make("全选", FluentIcons.SelectAllOnRegular, ExecuteSelectAllCommand),
            _ => throw new NotSupportedException()
        };
        _buttons[type] = created;
        return created;
    }

    protected override bool ShowAtCore(Control placementTarget, bool showAtPointer = false)
    {
        if (placementTarget is TextBox textBox &&
            PointerStateAssist.GetIsTouchMode(textBox) &&
            TryGetTextAnchor(textBox, out var anchor))
        {
            Placement = PlacementMode.Custom;
            CustomPopupPlacementCallback = parameters => PlaceAroundText(parameters, textBox, anchor);
            showAtPointer = false;
        }

        return base.ShowAtCore(placementTarget, showAtPointer);
    }

    private static bool TryGetTextAnchor(TextBox textBox, out Rect anchor)
    {
        anchor = default;
        var presenter = textBox.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault();
        if (presenter is null)
        {
            return false;
        }

        var selectionStart = Math.Min(textBox.SelectionStart, textBox.SelectionEnd);
        var selectionLength = Math.Abs(textBox.SelectionEnd - textBox.SelectionStart);
        Rect? presenterAnchor = null;

        if (selectionLength > 0)
        {
            foreach (var selectionRect in presenter.TextLayout.HitTestTextRange(selectionStart, selectionLength))
            {
                presenterAnchor = presenterAnchor?.Union(selectionRect) ?? selectionRect;
            }
        }
        else
        {
            var caretRect = presenter.TextLayout.HitTestTextPosition(textBox.CaretIndex);
            presenterAnchor = new Rect(caretRect.X, caretRect.Y, 1, caretRect.Height);
        }

        if (presenterAnchor is not { Height: > 0 } textAnchor ||
            presenter.TranslatePoint(textAnchor.TopLeft, textBox) is not { } topLeft ||
            presenter.TranslatePoint(textAnchor.BottomRight, textBox) is not { } bottomRight)
        {
            return false;
        }

        var visibleBounds = new Rect(textBox.Bounds.Size);
        anchor = new Rect(topLeft, bottomRight).Intersect(visibleBounds);
        return anchor.Height > 0;
    }

    private static void PlaceAroundText(CustomPopupPlacement parameters, TextBox textBox, Rect anchor)
    {
        var root = TopLevel.GetTopLevel(textBox);
        var transform = root is null ? null : textBox.TransformToVisual(root);
        if (transform is not null)
        {
            parameters.AnchorRectangle = anchor
                .Inflate(new Thickness(0, TextAnchorMargin))
                .TransformToAABB(transform.Value);
        }

        parameters.Anchor = PopupAnchor.Top;
        parameters.Gravity = PopupGravity.Top;
        parameters.ConstraintAdjustment = PopupPositionerConstraintAdjustment.FlipY |
                                          PopupPositionerConstraintAdjustment.SlideX;
    }

    [Flags]
    internal enum TextControlButtons
    {
        None = 0x0000,
        Cut = 0x0001,
        Copy = 0x0002,
        Paste = 0x0004,
        Undo = 0x0040,
        Redo = 0x0080,
        SelectAll = 0x0100
    }
}
