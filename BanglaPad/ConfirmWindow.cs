using Avalonia.Controls;
using Avalonia.Layout;

namespace BanglaPad;

public enum ConfirmChoice { Cancel, Save, Discard }

public sealed class ConfirmWindow : Window
{
    public ConfirmWindow()
    {
        Title = "Unsaved changes";
        Width = 420;
        Height = 190;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var save = new Button { Content = "Save", MinWidth = 80 };
        var discard = new Button { Content = "Discard", MinWidth = 80 };
        var cancel = new Button { Content = "Cancel", MinWidth = 80 };
        save.Click += (_, _) => Close(ConfirmChoice.Save);
        discard.Click += (_, _) => Close(ConfirmChoice.Discard);
        cancel.Click += (_, _) => Close(ConfirmChoice.Cancel);
        Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(24),
            Spacing = 18,
            Children =
            {
                new TextBlock { Text = "Save your changes?", FontSize = 19, FontWeight = Avalonia.Media.FontWeight.Bold },
                new TextBlock { Text = "Your document has unsaved changes." },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { cancel, discard, save }
                }
            }
        };
    }
}
