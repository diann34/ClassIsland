using System;
using Avalonia;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Enums.SettingsWindow;

namespace ClassIsland.Views.SettingPages;

[HidePageTitle]
[SettingsPageInfo("test-settings-page", "测试页面", SettingsPageCategory.Debug)]
public partial class TestSettingsPage : SettingsPageBase
{
    private string _navigationUri;

    public static readonly DirectProperty<TestSettingsPage, string> NavigationUriProperty = AvaloniaProperty.RegisterDirect<TestSettingsPage, string>(
        nameof(NavigationUri), o => o.NavigationUri, (o, v) => o.NavigationUri = v);

    public string NavigationUri
    {
        get => _navigationUri;
        set => SetAndRaise(NavigationUriProperty, ref _navigationUri, value);
    }

    public TestSettingsPage()
    {
        DataContext = this;
        InitializeComponent();
        throw new Exception();
    }

}

