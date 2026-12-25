using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace BanglaPad;

internal sealed class RenameWindow : Window
{
    private readonly TextBox _name;
    private readonly TextBlock _error;
    private readonly Func<string, string?> _rename;

    public RenameWindow(string name, bool isSaved, Func<string, string?> rename)
    {
        _rename = rename;
        Title = "Rename document";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _name = new TextBox { Name = "RenameName", Text = name };
        _error = new TextBlock { Name = "RenameError", Foreground = Brushes.IndianRed, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        var cancel = new Button { Content = "Cancel", MinWidth = 80 };
        var submit = new Button { Name = "RenameConfirm", Content = "Rename", MinWidth = 80 };
        cancel.Click += (_, _) => Close(false);
        submit.Click += (_, _) => Submit();
        _name.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Submit();
                e.Handled = true;
            }
        };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close(false);
                e.Handled = true;
            }
        };
        Opened += (_, _) => { _name.Focus(); _name.SelectAll(); };
        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 14,
            Children =
            {
                new TextBlock { Text = "Rename document", FontSize = 19, FontWeight = FontWeight.Bold },
                new TextBlock
                {
                    Text = isSaved
                        ? "Enter the new file name, including its extension."
                        : "Choose a name. The file will be created when you save.",
                    TextWrapping = TextWrapping.Wrap
                },
                _name,
                _error,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { cancel, submit }
                }
            }
        };
    }

    private void Submit()
    {
        var error = _rename(_name.Text ?? "");
        if (error is null)
            Close(true);
        else
        {
            _error.Text = error;
            _error.IsVisible = true;
            _name.Focus();
        }
    }
}
