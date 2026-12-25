using Avalonia.Controls;
using Avalonia.Layout;

namespace BanglaPad;

internal sealed class RecoveryWindow : Window
{
    public RecoveryWindow(int count)
    {
        Title = "Recover drafts";
        Width = 430;
        Height = 190;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var later = new Button { Content = "Not now", MinWidth = 90 };
        var restore = new Button { Content = "Restore", MinWidth = 90 };
        later.Click += (_, _) => Close(false);
        restore.Click += (_, _) => Close(true);
        Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(24),
            Spacing = 18,
            Children =
            {
                new TextBlock { Text = "Recover your writing?", FontSize = 19, FontWeight = Avalonia.Media.FontWeight.Bold },
                new TextBlock { Text = $"Found {count} unsaved draft(s) from a previous session." },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { later, restore }
                }
            }
        };
    }
}
