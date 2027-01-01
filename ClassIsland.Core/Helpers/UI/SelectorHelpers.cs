using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace ClassIsland.Core.Helpers.UI;

/// <summary>
/// Avalonia 样式选择器解析辅助类
/// </summary>
public static class SelectorHelpers
{
    public static Selector Parse(string expr, IDictionary<string, string> xmlns)
    {
        var xml =
            $"""
             <Style 
             xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
             xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
             xmlns:ci="http://classisland.tech/schemas/xaml/core"
             xmlns:fa="http://classisland.tech/schemas/xaml/core"
             {string.Join(' ', xmlns.Select(x => $"xmlns:{x.Key}=\"{x.Value}\""))}
             Selector="{expr}"/>
             """;
        var style = (Style)AvaloniaRuntimeXamlLoader.Load(xml);
        return style.Selector ?? throw new InvalidOperationException("样式返回了空的选择器");
    }
}
