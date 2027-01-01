using Avalonia.Controls;
using Avalonia.Media;
using ClassIsland.Core.Controls;
using ClassIsland.Core.Extensions.UI;

namespace ClassIsland.Core.Helpers.UI;

/// <summary>
/// <see cref="ContentDialog"/> 辅助类
/// </summary>
public static class ContentDialogHelper
{
    /// <summary>
    /// 显示确认提示框
    /// </summary>
    public static async Task<bool> ShowConfirmationDialog(string title, string body, string? confirmation = null, TopLevel? root = null, string positiveText = "确认", string negativeText = "取消")
    {
        var enablesConfirmation = !string.IsNullOrWhiteSpace(confirmation);
        var textBox = new TextBox();
        var stackPanel = new StackPanel()
        {
            Spacing = 6,
            Children =
            {
                new TextBlock()
                {
                    Text = body,
                    TextWrapping = TextWrapping.Wrap
                }
            }
        };
        if (enablesConfirmation)
        {
            stackPanel.Children.Add(textBox);
        }

        var dialog = new ContentDialog()
        {
            Title = title,
            Content = stackPanel,
            DefaultButton = ContentDialogButton.Primary,
            PrimaryButtonText = positiveText,
            CloseButtonText = negativeText
        };
        var r = await dialog.ShowAsyncAuto(root);
        if (r != ContentDialogResult.Primary)
        {
            return false;
        }

        if (!enablesConfirmation)
            return true;
        if (textBox.Text == confirmation)
            return true;
        root?.ShowWarningToast("验证结果不正确，请重新输入。");
        return false;
    }
}
