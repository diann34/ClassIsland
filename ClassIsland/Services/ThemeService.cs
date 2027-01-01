using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Themes.Fluent2;
using Avalonia.Threading;
using ClassIsland.Core;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Models.Theming;
using ClassIsland.Models;
using ClassIsland.Styling;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ClassIsland.Services;

public class ThemeService : IHostedService, IThemeService
{
    private SettingsService? _settingsService;
    private Settings? _settings;
    private INotifyCollectionChanged? _wallpaperPalette;
    private IPlatformSettings? _platformSettings;
    private TopLevel? _mainWindowThemeHost;
    private ResourceDictionary? _mainWindowAccentResources;
    private Color? _mainWindowAccent;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
    }

    public ILogger<ThemeService> Logger { get; }

    public event EventHandler<ThemeUpdatedEventArgs>? ThemeUpdated;

    public ThemeService(ILogger<ThemeService> logger)
    {
        Logger = logger;
    }

    public int CurrentRealThemeMode { get; set; } = 0;

    internal void Initialize(SettingsService settingsService)
    {
        _settingsService = settingsService;
        settingsService.PropertyChanged += SettingsServiceOnPropertyChanged;
        AppBase.Current.AppStopping += AppOnStopping;
        ObserveSettings();

        _platformSettings = AppBase.Current.PlatformSettings;
        if (_platformSettings != null)
        {
            _platformSettings.ColorValuesChanged += PlatformSettingsOnColorValuesChanged;
        }
    }

    internal void SetMainWindowThemeHost(TopLevel? host)
    {
        if (ReferenceEquals(host, _mainWindowThemeHost))
        {
            return;
        }

        _mainWindowThemeHost?.ClearValue(TopLevel.RequestedThemeVariantProperty);
        SetMainWindowAccent(null);
        _mainWindowThemeHost = host;
        UpdateMainWindowTheme();
    }

    private void SettingsServiceOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsService.Settings))
        {
            RunOnUiThread(ObserveSettings);
        }
    }

    private void ObserveSettings()
    {
        if (_settingsService == null)
        {
            return;
        }

        if (_settings != null)
        {
            _settings.PropertyChanged -= SettingsOnPropertyChanged;
        }
        _settings = _settingsService.Settings;
        _settings.PropertyChanged += SettingsOnPropertyChanged;
        ObserveWallpaperPalette(_settings.WallpaperColorPlatte);
        UpdateApplicationTheme();
        UpdateMainWindowTheme();
    }

    private void ObserveWallpaperPalette(INotifyCollectionChanged? palette)
    {
        if (_wallpaperPalette != null)
        {
            _wallpaperPalette.CollectionChanged -= WallpaperPaletteOnCollectionChanged;
        }
        _wallpaperPalette = palette;
        if (_wallpaperPalette != null)
        {
            _wallpaperPalette.CollectionChanged += WallpaperPaletteOnCollectionChanged;
        }
    }

    private void SettingsOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(Settings.WallpaperColorPlatte):
                RunOnUiThread(() =>
                {
                    ObserveWallpaperPalette(_settings?.WallpaperColorPlatte);
                    UpdateApplicationTheme();
                });
                break;
            case nameof(Settings.Theme):
            case nameof(Settings.ColorSource):
            case nameof(Settings.PrimaryColor):
            case nameof(Settings.SelectedPlatteIndex):
                RunOnUiThread(UpdateApplicationTheme);
                break;
            case nameof(Settings.IsMainWindowThemeOverrideEnabled):
            case nameof(Settings.MainWindowTheme):
            case nameof(Settings.IsMainWindowColorSourceOverrideEnabled):
            case nameof(Settings.MainWindowColorSource):
            case nameof(Settings.MainWindowPrimaryColor):
                RunOnUiThread(UpdateMainWindowTheme);
                break;
        }
    }

    private void WallpaperPaletteOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_settings?.ColorSource is 1 or 3)
        {
            RunOnUiThread(UpdateApplicationTheme);
        }
    }

    private void PlatformSettingsOnColorValuesChanged(object? sender, PlatformColorValues e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_settings?.ColorSource == 2)
            {
                InvalidateCachingStyles();
                UpdateApplicationAccentBrush();
            }
            UpdateMainWindowTheme();
        });
    }

    private void AppOnStopping(object? sender, EventArgs e)
    {
        AppBase.Current.AppStopping -= AppOnStopping;
        if (_platformSettings != null)
        {
            _platformSettings.ColorValuesChanged -= PlatformSettingsOnColorValuesChanged;
        }
        if (_settingsService != null)
        {
            _settingsService.PropertyChanged -= SettingsServiceOnPropertyChanged;
            _settingsService = null;
        }
        if (_settings != null)
        {
            _settings.PropertyChanged -= SettingsOnPropertyChanged;
            _settings = null;
        }
        ObserveWallpaperPalette(null);
        SetMainWindowThemeHost(null);
    }

    private static void RunOnUiThread(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            action();
        }
        else
        {
            Dispatcher.UIThread.Post(action);
        }
    }

    private void UpdateApplicationTheme()
    {
        if (_settings is not { } settings)
        {
            return;
        }

        Color? primary = settings.ColorSource switch
        {
            0 => settings.PrimaryColor,
            1 or 3 when settings.SelectedPlatteIndex >= 0 => settings.SelectedPlatte,
            2 => null,
            _ => Colors.DodgerBlue
        };
        SetTheme(settings.Theme, primary);
    }

    private void UpdateMainWindowTheme()
    {
        if (_mainWindowThemeHost is not { } host || _settings is not { } settings)
        {
            return;
        }

        var systemColors = _platformSettings?.GetColorValues();
        if (settings.IsMainWindowThemeOverrideEnabled)
        {
            host.RequestedThemeVariant = GetExplicitThemeVariant(settings.MainWindowTheme)
                ?? (systemColors?.ThemeVariant == PlatformThemeVariant.Dark
                    ? ThemeVariant.Dark
                    : ThemeVariant.Light);
        }
        else
        {
            host.ClearValue(TopLevel.RequestedThemeVariantProperty);
        }

        Color? accent = settings.IsMainWindowColorSourceOverrideEnabled
            ? settings.MainWindowColorSource == 0
                ? settings.MainWindowPrimaryColor
                : systemColors?.AccentColor1 ?? Colors.SlateBlue
            : null;
        SetMainWindowAccent(accent);
    }

    private void SetMainWindowAccent(Color? accent)
    {
        if (_mainWindowThemeHost is not { } host || accent == _mainWindowAccent)
        {
            return;
        }

        if (_mainWindowAccentResources != null)
        {
            host.Resources.MergedDictionaries.Remove(_mainWindowAccentResources);
        }
        _mainWindowAccent = accent;
        _mainWindowAccentResources = accent is { } color ? CreateAccentResources(color) : null;
        if (_mainWindowAccentResources != null)
        {
            host.Resources.MergedDictionaries.Add(_mainWindowAccentResources);
        }
    }

    private static ResourceDictionary CreateAccentResources(Color accent)
    {
        var light1 = LightenColor(accent, 0.15f);
        var light2 = LightenColor(accent, 0.30f);
        var light3 = LightenColor(accent, 0.45f);
        var dark1 = LightenColor(accent, -0.15f);
        var dark2 = LightenColor(accent, -0.30f);
        var dark3 = LightenColor(accent, -0.45f);

        return new ResourceDictionary
        {
            ["SystemAccentColor"] = accent,
            ["SystemAccentColorLight1"] = light1,
            ["SystemAccentColorLight2"] = light2,
            ["SystemAccentColorLight3"] = light3,
            ["SystemAccentColorDark1"] = dark1,
            ["SystemAccentColorDark2"] = dark2,
            ["SystemAccentColorDark3"] = dark3,
            ["CustomizedAccentBarBackground1Brush"] = new SolidColorBrush(accent, 0.10),
            ThemeDictionaries =
            {
                [ThemeVariant.Light] = CreateAccentBrushes(accent, dark1, dark2, dark3, accent),
                [ThemeVariant.Dark] = CreateAccentBrushes(accent, light2, light3, light3, light2)
            }
        };
    }

    private static Color LightenColor(Color color, float percent)
    {
        var hsl = color.ToHsl();
        var l = Math.Clamp(hsl.L + hsl.L * percent, 0.0, 1.0);
        return HslColor.ToRgb(hsl.H, hsl.S, l, hsl.A);
    }

    private static ResourceDictionary CreateAccentBrushes(Color accent, Color fill, Color text,
        Color secondaryText, Color attention)
    {
        return new ResourceDictionary
        {
            ["AccentFillColorSelectedTextBackgroundBrush"] = new SolidColorBrush(accent),
            ["AccentFillColorDefaultBrush"] = new SolidColorBrush(fill),
            ["AccentFillColorSecondaryBrush"] = new SolidColorBrush(fill, 0.9),
            ["AccentFillColorTertiaryBrush"] = new SolidColorBrush(fill, 0.8),
            ["AccentTextFillColorPrimaryBrush"] = new SolidColorBrush(text),
            ["AccentTextFillColorSecondaryBrush"] = new SolidColorBrush(secondaryText),
            ["AccentTextFillColorTertiaryBrush"] = new SolidColorBrush(fill),
            ["SystemFillColorAttentionBrush"] = new SolidColorBrush(attention)
        };
    }

    public void SetTheme(int themeMode, Color? primary)
    {
        var fluent2Theme = FindStyle<Fluent2Theme>(Application.Current!.Styles);
        if (fluent2Theme == null)
        {
            return;
        }

        var requestedThemeVariant = GetExplicitThemeVariant(themeMode);
        AppBase.Current.RequestedThemeVariant = requestedThemeVariant ?? ThemeVariant.Default;

        if (primary is { } accent)
        {
            SetPaletteAccent(fluent2Theme, ThemeVariant.Light, accent);
            SetPaletteAccent(fluent2Theme, ThemeVariant.Dark, accent);
        }
        else
        {
            fluent2Theme.Palettes.Clear();
        }

        InvalidateCachingStyles();
        UpdateApplicationAccentBrush();
    }

    private static void SetPaletteAccent(Fluent2Theme theme, ThemeVariant variant, Color accent)
    {
        if (theme.Palettes.TryGetValue(variant, out var palette))
        {
            palette.Accent = accent;
        }
        else
        {
            theme.Palettes[variant] = new ColorPaletteResources { Accent = accent };
        }
    }

    private static void InvalidateCachingStyles()
    {
        if (Application.Current != null)
        {
            FindStyle<ResourceLookupCachingStyles>(Application.Current.Styles)?.Invalidate();
        }
    }

    private static ThemeVariant? GetExplicitThemeVariant(int themeMode) => themeMode switch
    {
        1 => ThemeVariant.Light,
        2 => ThemeVariant.Dark,
        _ => null
    };

    private static void UpdateApplicationAccentBrush()
    {
        var brush = AppBase.Current.TryFindResource("AccentFillColorSelectedTextBackgroundBrush",
            AppBase.Current.ActualThemeVariant, out var v)
            ? v as SolidColorBrush
            : null;
        var newBrush = brush == null ? null : new SolidColorBrush(brush.Color, 0.10);
        if (newBrush != null)
        {
            AppBase.Current.Resources["CustomizedAccentBarBackground1Brush"] = newBrush;
        }
    }

    private static T? FindStyle<T>(IStyle root) where T : class, IStyle
    {
        if (root is T match)
        {
            return match;
        }

        foreach (var child in root.Children)
        {
            var found = FindStyle<T>(child);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
