using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;
using Avalonia.Platform;
using ClassIsland.Core.Helpers.UI;
using ClassIsland.Core.Icons;

namespace ClassIsland.Core.Controls;

public enum Symbol
{
    ChevronRight,
    ChevronDown,
    ChevronUp,
    ChevronLeft,
    More,
    Refresh,
    Remove,
    Dismiss,
    Cancel,
    Accept,
    Checkmark,
    Back,
    GlobalNavigationButton,
    Setting,
    Settings,
    Find,
    Search,
    Add,
    Delete,
    Edit,
    Save,
    Cut,
    Copy,
    Paste,
    Undo,
    Redo,
    SelectAll,
    Info,
    Important,
    Warning,
    ErrorBadge
}

public static class SymbolGlyphMapper
{
    public static string GetGlyph(Symbol symbol) => symbol switch
    {
        Symbol.ChevronRight => FluentIcons.ChevronRightRegular,
        Symbol.ChevronDown => FluentIcons.ChevronDownRegular,
        Symbol.ChevronUp => FluentIcons.ChevronUpRegular,
        Symbol.ChevronLeft => FluentIcons.ChevronLeftRegular,
        Symbol.More => FluentIcons.MoreHorizontalRegular,
        Symbol.Refresh => FluentIcons.ArrowClockwiseRegular,
        Symbol.Remove => FluentIcons.SubtractRegular,
        Symbol.Dismiss or Symbol.Cancel => FluentIcons.DismissRegular,
        Symbol.Accept or Symbol.Checkmark => FluentIcons.CheckmarkRegular,
        Symbol.Back => FluentIcons.ArrowLeftRegular,
        Symbol.GlobalNavigationButton => FluentIcons.NavigationRegular,
        Symbol.Setting or Symbol.Settings => FluentIcons.SettingsRegular,
        Symbol.Find or Symbol.Search => FluentIcons.SearchRegular,
        Symbol.Add => FluentIcons.AddRegular,
        Symbol.Delete => FluentIcons.DeleteRegular,
        Symbol.Edit => FluentIcons.EditRegular,
        Symbol.Save => FluentIcons.SaveRegular,
        Symbol.Cut => FluentIcons.CutRegular,
        Symbol.Copy => FluentIcons.CopyRegular,
        Symbol.Paste => FluentIcons.ClipboardPasteRegular,
        Symbol.Undo => FluentIcons.ArrowUndoRegular,
        Symbol.Redo => FluentIcons.ArrowRedoRegular,
        Symbol.SelectAll => FluentIcons.SelectAllOnRegular,
        Symbol.Info => FluentIcons.InfoFilled,
        Symbol.Important or Symbol.Warning => FluentIcons.WarningFilled,
        Symbol.ErrorBadge => FluentIcons.ErrorCircleFilled,
        _ => FluentIcons.IconsRegular
    };
}

public sealed class IconSourceTypeConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is string text)
        {
            var trimmed = text.Trim();
            if (Enum.TryParse<Symbol>(trimmed, ignoreCase: true, out var symbol))
            {
                return new SymbolIconSource { Symbol = symbol };
            }

            if (IconExpressionHelper.TryParse(trimmed, out var parsed))
            {
                return parsed;
            }

            if (!string.IsNullOrEmpty(trimmed))
            {
                return new FluentIconSource(trimmed);
            }
        }

        return base.ConvertFrom(context, culture, value);
    }
}

[TypeConverter(typeof(IconSourceTypeConverter))]
public abstract class IconSource : AvaloniaObject
{
    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        AvaloniaProperty.Register<IconSource, IBrush?>(nameof(Foreground));

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public IconElement? CreateIconElement()
    {
        var element = CreateIconElementCore();
        if (element != null && IsSet(ForegroundProperty) && Foreground != null)
        {
            element.Foreground = Foreground;
        }

        return element;
    }

    protected abstract IconElement? CreateIconElementCore();
}

public class FontIcon : IconElement
{
    public static readonly StyledProperty<string?> GlyphProperty =
        AvaloniaProperty.Register<FontIcon, string?>(nameof(Glyph));

    private TextLayout? _textLayout;

    static FontIcon()
    {
        AffectsMeasure<FontIcon>(GlyphProperty, FontFamilyProperty, FontSizeProperty, FontWeightProperty, FontStyleProperty);
        AffectsRender<FontIcon>(ForegroundProperty, GlyphProperty, FontFamilyProperty, FontSizeProperty, FontWeightProperty, FontStyleProperty);
    }

    public string? Glyph
    {
        get => GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == GlyphProperty ||
            change.Property == FontFamilyProperty ||
            change.Property == FontSizeProperty ||
            change.Property == FontWeightProperty ||
            change.Property == FontStyleProperty ||
            change.Property == ForegroundProperty)
        {
            _textLayout = null;
        }
    }

    private TextLayout? EnsureLayout()
    {
        if (string.IsNullOrEmpty(Glyph))
        {
            return null;
        }

        var fontSize = FontSize > 0 ? FontSize : 16;
        return _textLayout ??= new TextLayout(
            Glyph,
            new Typeface(FontFamily, FontStyle, FontWeight),
            fontSize,
            Foreground);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var layout = EnsureLayout();
        if (layout == null)
        {
            return default;
        }

        return new Size(layout.WidthIncludingTrailingWhitespace, layout.Height);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var layout = EnsureLayout();
        if (layout == null)
        {
            return;
        }

        var x = (Bounds.Width - layout.WidthIncludingTrailingWhitespace) / 2;
        var y = (Bounds.Height - layout.Height) / 2;
        using (context.PushClip(new Rect(Bounds.Size)))
        {
            layout.Draw(context, new Point(x, y));
        }
    }
}

public class FontIconSource : IconSource
{
    public static readonly StyledProperty<FontFamily> FontFamilyProperty =
        AvaloniaProperty.Register<FontIconSource, FontFamily>(nameof(FontFamily), FontFamily.Default);

    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<FontIconSource, double>(nameof(FontSize), 20.0);

    public static readonly StyledProperty<FontStyle> FontStyleProperty =
        AvaloniaProperty.Register<FontIconSource, FontStyle>(nameof(FontStyle), FontStyle.Normal);

    public static readonly StyledProperty<FontWeight> FontWeightProperty =
        AvaloniaProperty.Register<FontIconSource, FontWeight>(nameof(FontWeight), FontWeight.Normal);

    public static readonly StyledProperty<string?> GlyphProperty =
        AvaloniaProperty.Register<FontIconSource, string?>(nameof(Glyph));

    public FontFamily FontFamily
    {
        get => GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public FontStyle FontStyle
    {
        get => GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    public FontWeight FontWeight
    {
        get => GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    public string? Glyph
    {
        get => GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    protected override IconElement? CreateIconElementCore()
    {
        var icon = new FontIcon
        {
            FontFamily = FontFamily,
            FontStyle = FontStyle,
            FontWeight = FontWeight,
            Glyph = Glyph
        };
        if (IsSet(FontSizeProperty))
        {
            icon.FontSize = FontSize;
        }

        return icon;
    }
}

public class SymbolIcon : FontIcon
{
    public static readonly StyledProperty<Symbol> SymbolProperty =
        AvaloniaProperty.Register<SymbolIcon, Symbol>(nameof(Symbol));

    public Symbol Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    public SymbolIcon()
    {
        FontFamily = AppBase.FluentIconsFontFamily;
        Glyph = SymbolGlyphMapper.GetGlyph(Symbol);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SymbolProperty)
        {
            Glyph = SymbolGlyphMapper.GetGlyph(change.GetNewValue<Symbol>());
        }
    }
}

public class SymbolIconSource : IconSource
{
    public static readonly StyledProperty<Symbol> SymbolProperty =
        AvaloniaProperty.Register<SymbolIconSource, Symbol>(nameof(Symbol));

    public static readonly StyledProperty<double> FontSizeProperty =
        AvaloniaProperty.Register<SymbolIconSource, double>(nameof(FontSize), 20.0);

    public Symbol Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    public double FontSize
    {
        get => GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    protected override IconElement? CreateIconElementCore()
    {
        var icon = new SymbolIcon
        {
            Symbol = Symbol
        };
        if (IsSet(FontSizeProperty))
        {
            icon.FontSize = FontSize;
        }

        return icon;
    }
}

public class ImageIcon : IconElement
{
    public static readonly StyledProperty<IImage?> SourceProperty =
        AvaloniaProperty.Register<ImageIcon, IImage?>(nameof(Source));

    static ImageIcon()
    {
        AffectsMeasure<ImageIcon>(SourceProperty);
        AffectsRender<ImageIcon>(SourceProperty);
    }

    public IImage? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Source == null)
        {
            return default;
        }

        return Stretch.Uniform.CalculateSize(availableSize, Source.Size, StretchDirection.Both);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Source == null || Source.Size.Width <= 0 || Source.Size.Height <= 0)
        {
            return;
        }

        var size = Stretch.Uniform.CalculateSize(Bounds.Size, Source.Size, StretchDirection.Both);
        var destRect = new Rect(
            (Bounds.Width - size.Width) / 2,
            (Bounds.Height - size.Height) / 2,
            size.Width,
            size.Height);
        context.DrawImage(Source, new Rect(Source.Size), destRect);
    }
}

public class ImageIconSource : IconSource
{
    public static readonly StyledProperty<IImage?> SourceProperty =
        AvaloniaProperty.Register<ImageIconSource, IImage?>(nameof(Source));

    public IImage? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    protected override IconElement? CreateIconElementCore() =>
        new ImageIcon { Source = Source };
}

public class BitmapIcon : IconElement
{
    public static readonly StyledProperty<Uri?> UriSourceProperty =
        AvaloniaProperty.Register<BitmapIcon, Uri?>(nameof(UriSource));

    public static readonly StyledProperty<bool> ShowAsMonochromeProperty =
        AvaloniaProperty.Register<BitmapIcon, bool>(nameof(ShowAsMonochrome), true);

    private Bitmap? _bitmap;
    private WriteableBitmap? _tintedBitmap;
    private Color? _tintedColor;

    static BitmapIcon()
    {
        AffectsMeasure<BitmapIcon>(UriSourceProperty);
        AffectsRender<BitmapIcon>(UriSourceProperty, ShowAsMonochromeProperty, ForegroundProperty);
    }

    public Uri? UriSource
    {
        get => GetValue(UriSourceProperty);
        set => SetValue(UriSourceProperty, value);
    }

    public bool ShowAsMonochrome
    {
        get => GetValue(ShowAsMonochromeProperty);
        set => SetValue(ShowAsMonochromeProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == UriSourceProperty)
        {
            DisposeBitmaps();
            LoadBitmap(change.GetNewValue<Uri?>());
        }
        else if (change.Property == ShowAsMonochromeProperty || change.Property == ForegroundProperty)
        {
            _tintedBitmap?.Dispose();
            _tintedBitmap = null;
            _tintedColor = null;
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _tintedBitmap?.Dispose();
        _tintedBitmap = null;
        _tintedColor = null;
    }

    private void DisposeBitmaps()
    {
        _tintedBitmap?.Dispose();
        _tintedBitmap = null;
        _tintedColor = null;
        _bitmap?.Dispose();
        _bitmap = null;
    }

    private void LoadBitmap(Uri? uri)
    {
        if (uri == null)
        {
            return;
        }

        try
        {
            if (uri.IsAbsoluteUri && uri.Scheme == "avares")
            {
                using var stream = AssetLoader.Open(uri);
                _bitmap = new Bitmap(stream);
            }
            else if (uri.IsAbsoluteUri && uri.IsFile && File.Exists(uri.LocalPath))
            {
                _bitmap = new Bitmap(uri.LocalPath);
            }
            else if (!uri.IsAbsoluteUri)
            {
                var str = uri.OriginalString;
                if (File.Exists(str))
                {
                    _bitmap = new Bitmap(str);
                }
                else
                {
                    var avaresUri = new Uri(str.StartsWith('/') ? $"avares://ClassIsland{str}" : $"avares://ClassIsland/{str}");
                    if (AssetLoader.Exists(avaresUri))
                    {
                        using var stream = AssetLoader.Open(avaresUri);
                        _bitmap = new Bitmap(stream);
                    }
                }
            }
        }
        catch
        {
            _bitmap = null;
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_bitmap == null)
        {
            return default;
        }

        return Stretch.Uniform.CalculateSize(availableSize, _bitmap.Size, StretchDirection.Both);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_bitmap == null || _bitmap.Size.Width <= 0 || _bitmap.Size.Height <= 0)
        {
            return;
        }

        IImage toDraw = _bitmap;
        if (ShowAsMonochrome && Foreground is ISolidColorBrush solid)
        {
            toDraw = GetOrCreateTinted(_bitmap, solid.Color);
        }

        var size = Stretch.Uniform.CalculateSize(Bounds.Size, _bitmap.Size, StretchDirection.Both);
        var destRect = new Rect(
            (Bounds.Width - size.Width) / 2,
            (Bounds.Height - size.Height) / 2,
            size.Width,
            size.Height);
        context.DrawImage(toDraw, new Rect(_bitmap.Size), destRect);
    }

    private WriteableBitmap GetOrCreateTinted(Bitmap source, Color color)
    {
        if (_tintedBitmap != null && _tintedColor == color)
        {
            return _tintedBitmap;
        }

        _tintedBitmap?.Dispose();
        var wb = new WriteableBitmap(source.PixelSize, source.Dpi, PixelFormat.Bgra8888, AlphaFormat.Premul);
        using (var fb = wb.Lock())
        {
            source.CopyPixels(fb);
            var pixels = new byte[checked(fb.RowBytes * fb.Size.Height)];
            Marshal.Copy(fb.Address, pixels, 0, pixels.Length);
            for (var i = 0; i + 3 < pixels.Length; i += 4)
            {
                var a = (byte)((pixels[i + 3] * color.A + 127) / 255);
                pixels[i] = (byte)((color.B * a + 127) / 255);
                pixels[i + 1] = (byte)((color.G * a + 127) / 255);
                pixels[i + 2] = (byte)((color.R * a + 127) / 255);
                pixels[i + 3] = a;
            }
            Marshal.Copy(pixels, 0, fb.Address, pixels.Length);
        }

        _tintedColor = color;
        _tintedBitmap = wb;
        return wb;
    }
}

public class BitmapIconSource : IconSource
{
    public static readonly StyledProperty<Uri?> UriSourceProperty =
        AvaloniaProperty.Register<BitmapIconSource, Uri?>(nameof(UriSource));

    public static readonly StyledProperty<bool> ShowAsMonochromeProperty =
        AvaloniaProperty.Register<BitmapIconSource, bool>(nameof(ShowAsMonochrome), true);

    public Uri? UriSource
    {
        get => GetValue(UriSourceProperty);
        set => SetValue(UriSourceProperty, value);
    }

    public bool ShowAsMonochrome
    {
        get => GetValue(ShowAsMonochromeProperty);
        set => SetValue(ShowAsMonochromeProperty, value);
    }

    protected override IconElement? CreateIconElementCore() =>
        new BitmapIcon
        {
            UriSource = UriSource,
            ShowAsMonochrome = ShowAsMonochrome
        };
}

public class PathIconSource : IconSource
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<PathIconSource, Geometry?>(nameof(Data));

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    protected override IconElement? CreateIconElementCore() =>
        new PathIcon { Data = Data };
}

public class IconSourceElement : IconElement
{
    public static readonly StyledProperty<IconSource?> IconSourceProperty =
        AvaloniaProperty.Register<IconSourceElement, IconSource?>(nameof(IconSource));

    private IconElement? _child;

    public IconSource? IconSource
    {
        get => GetValue(IconSourceProperty);
        set => SetValue(IconSourceProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IconSourceProperty)
        {
            UpdateChild(change.GetNewValue<IconSource?>());
        }
    }

    private void UpdateChild(IconSource? source)
    {
        if (_child != null)
        {
            LogicalChildren.Remove(_child);
            VisualChildren.Remove(_child);
            _child = null;
        }

        _child = source?.CreateIconElement();
        if (_child != null)
        {
            LogicalChildren.Add(_child);
            VisualChildren.Add(_child);
        }

        InvalidateMeasure();
        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_child == null)
        {
            return default;
        }

        _child.Measure(availableSize);
        return _child.DesiredSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        _child?.Arrange(new Rect(finalSize));
        return finalSize;
    }
}
