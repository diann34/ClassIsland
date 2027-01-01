using System.Reactive.Linq;
using System.Runtime.InteropServices;
using AsyncImageLoader;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ClassIsland.Core.Controls;
using ClassIsland.Core.Controls.IconSources;
using ClassIsland.Core.Enums.UI;

namespace ClassIsland.Core.Helpers.UI;

/// <summary>
/// 将图标表达式或图标源渲染为位图的辅助类。
/// </summary>
public static class IconBitmapHelper
{
    private static readonly TimeSpan ImageLoadTimeout = TimeSpan.FromSeconds(30);

    public static Task<Bitmap> RenderAsync(string iconExpression,
        IconBitmapRenderMode mode = IconBitmapRenderMode.Color, int size = 64,
        CancellationToken cancellationToken = default) =>
        RenderAsync(iconExpression, mode, null, size, cancellationToken);

    public static Task<Bitmap> RenderAsync(string iconExpression,
        IconBitmapRenderMode mode, Color? monochromeColor, int size = 64,
        CancellationToken cancellationToken = default) =>
        RenderCoreAsync(iconExpression, mode, monochromeColor, size, cancellationToken, null);

    public static Task<Bitmap> RenderAsync(string iconExpression, Color? foreground,
        IconBitmapRenderMode mode = IconBitmapRenderMode.Color, int size = 64,
        CancellationToken cancellationToken = default) =>
        RenderCoreAsync(iconExpression, mode, null, size, cancellationToken, foreground);

    private static async Task<Bitmap> RenderCoreAsync(string iconExpression, IconBitmapRenderMode mode,
        Color? monochromeColor, int size, CancellationToken cancellationToken, Color? foreground)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(iconExpression);
        ValidateParameters(mode, size);
        cancellationToken.ThrowIfCancellationRequested();
        var source = await Dispatcher.UIThread.InvokeAsync(() => IconExpressionHelper.Parse(iconExpression),
            DispatcherPriority.Normal, cancellationToken);
        return await RenderCoreAsync(source, mode, monochromeColor, size, cancellationToken, foreground);
    }

    public static Task<Bitmap> RenderAsync(IconSource iconSource,
        IconBitmapRenderMode mode = IconBitmapRenderMode.Color, int size = 64,
        CancellationToken cancellationToken = default) =>
        RenderAsync(iconSource, mode, null, size, cancellationToken);

    public static Task<Bitmap> RenderAsync(IconSource iconSource,
        IconBitmapRenderMode mode, Color? monochromeColor, int size = 64,
        CancellationToken cancellationToken = default) =>
        RenderCoreAsync(iconSource, mode, monochromeColor, size, cancellationToken, null);

    public static Task<Bitmap> RenderAsync(IconSource iconSource, Color? foreground,
        IconBitmapRenderMode mode = IconBitmapRenderMode.Color, int size = 64,
        CancellationToken cancellationToken = default) =>
        RenderCoreAsync(iconSource, mode, null, size, cancellationToken, foreground);

    private static async Task<Bitmap> RenderCoreAsync(IconSource iconSource, IconBitmapRenderMode mode,
        Color? monochromeColor, int size, CancellationToken cancellationToken, Color? foreground)
    {
        ArgumentNullException.ThrowIfNull(iconSource);
        ValidateParameters(mode, size);
        cancellationToken.ThrowIfCancellationRequested();

        var imageUri = await Dispatcher.UIThread.InvokeAsync(
            () => (iconSource as AdvancedImageIconSource)?.Uri, DispatcherPriority.Normal, cancellationToken);
        Bitmap? image = null;
        if (iconSource is AdvancedImageIconSource)
        {
            if (string.IsNullOrWhiteSpace(imageUri))
            {
                throw new InvalidOperationException("图标图片地址为空。");
            }

            try
            {
                image = await ImageLoader.AsyncImageLoader.ProvideImageAsync(imageUri)
                    .WaitAsync(ImageLoadTimeout, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not (OperationCanceledException or TimeoutException))
            {
                throw new InvalidOperationException($"无法加载图标图片：{imageUri}", exception);
            }
            if (image == null)
            {
                throw new InvalidOperationException($"无法加载图标图片：{imageUri}");
            }
        }

        return await Dispatcher.UIThread.InvokeAsync(() => Render(iconSource, image, mode, size, monochromeColor, foreground),
            DispatcherPriority.Normal, cancellationToken);
    }

    private static void ValidateParameters(IconBitmapRenderMode mode, int size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        if (mode is not (IconBitmapRenderMode.Color or IconBitmapRenderMode.Monochrome))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }

    private static Bitmap Render(IconSource source, Bitmap? image, IconBitmapRenderMode mode, int size,
        Color? monochromeColor, Color? foreground)
    {
        var icon = new IconSourceElement
        {
            IconSource = image == null ? source : new ImageIconSource { Source = image },
            Foreground = source.Foreground ?? Brushes.Black
        };
        var viewbox = new Viewbox
        {
            Child = icon,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.Both
        };
        var border = new Border
        {
            Child = viewbox,
            Background = mode == IconBitmapRenderMode.Color ? Brushes.White : null,
            Padding = mode == IconBitmapRenderMode.Color ? new Thickness(size / 8.0) : default,
            CornerRadius = mode == IconBitmapRenderMode.Color ? new CornerRadius(size * (3 / 16.0)) : default
        };
        var scope = new ThemeVariantScope
        {
            RequestedThemeVariant = ThemeVariant.Light,
            Child = border,
            Width = size,
            Height = size
        };
        var bitmap = new RenderTargetBitmap(new PixelSize(size, size), new Vector(96, 96));
        try
        {
            scope.BeginInit();
            scope.EndInit();
            scope.Measure(new Size(size, size));
            if (mode == IconBitmapRenderMode.Color && foreground is { } color)
            {
                var brush = new SolidColorBrush(color);
                foreach (var control in icon.GetVisualDescendants().OfType<Control>())
                {
                    if (control is FontIcon or TextBlock)
                    {
                        control.SetValue(TextElement.ForegroundProperty, brush);
                    }
                }
            }
            scope.Arrange(new Rect(0, 0, size, size));
            bitmap.Render(scope);
            if (mode == IconBitmapRenderMode.Color)
            {
                return bitmap;
            }

            var grayscale = ConvertToMonochrome(bitmap, monochromeColor);
            bitmap.Dispose();
            return grayscale;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
        finally
        {
            var controls = icon.GetVisualDescendants().OfType<Control>().Prepend(icon).ToArray();
            icon.IconSource = null;
            viewbox.Child = null;
            border.Child = null;
            scope.Child = null;
            foreach (var control in controls)
            {
                foreach (var property in AvaloniaPropertyRegistry.Instance.GetRegistered(control))
                {
                    if (!property.IsDirect && !property.IsReadOnly)
                    {
                        BindingOperations.GetBindingExpressionBase(control, property)?.Dispose();
                        control.Bind(property, Observable.Empty<object>()).Dispose();
                        control.ClearValue(property);
                    }
                }
            }
        }
    }

    private static Bitmap ConvertToMonochrome(Bitmap source, Color? monochromeColor)
    {
        var bitmap = new WriteableBitmap(source.PixelSize, source.Dpi, PixelFormat.Bgra8888, AlphaFormat.Premul);
        try
        {
            using var framebuffer = bitmap.Lock();
            source.CopyPixels(framebuffer);
            var pixels = new byte[checked(framebuffer.RowBytes * framebuffer.Size.Height)];
            Marshal.Copy(framebuffer.Address, pixels, 0, pixels.Length);
            for (var y = 0; y < framebuffer.Size.Height; y++)
            {
                for (var x = 0; x < framebuffer.Size.Width; x++)
                {
                    var offset = y * framebuffer.RowBytes + x * 4;
                    var gray = (byte)((299 * pixels[offset + 2] + 587 * pixels[offset + 1] +
                                       114 * pixels[offset] + 500) / 1000);
                    if (monochromeColor is { } color)
                    {
                        var originalAlpha = pixels[offset + 3];
                        var alpha = (byte)((originalAlpha * color.A + 127) / 255);
                        pixels[offset] = TintChannel(color.B, gray, originalAlpha, alpha);
                        pixels[offset + 1] = TintChannel(color.G, gray, originalAlpha, alpha);
                        pixels[offset + 2] = TintChannel(color.R, gray, originalAlpha, alpha);
                        pixels[offset + 3] = alpha;
                        continue;
                    }
                    pixels[offset] = pixels[offset + 1] = pixels[offset + 2] = gray;
                }
            }
            Marshal.Copy(pixels, 0, framebuffer.Address, pixels.Length);
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    private static byte TintChannel(byte color, byte gray, byte originalAlpha, byte alpha)
    {
        if (originalAlpha == 0)
        {
            return 0;
        }
        var denominator = originalAlpha * 255;
        return (byte)(((gray * 255 + (originalAlpha - gray) * color) * alpha + denominator / 2) / denominator);
    }
}
