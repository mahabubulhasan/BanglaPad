using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BanglaPad;
using System.Reflection;

var screenshotPath = Environment.GetEnvironmentVariable("BANGLAPAD_HEADLESS_SCREENSHOT");
var builder = AppBuilder.Configure<App>();
if (screenshotPath is not null)
    builder = builder.UseSkia();
builder.UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = screenshotPath is null }).SetupWithoutStarting();

var recoveryRoot = Path.Combine(Path.GetTempPath(), $"BanglaPad-headless-{Guid.NewGuid():N}");
var window = new MainWindow(recoveryRoot);
if (Environment.GetEnvironmentVariable("BANGLAPAD_HEADLESS_DARK") == "1")
    window.RequestedThemeVariant = ThemeVariant.Dark;
window.Show();
if (window.Icon is null)
    throw new Exception("Main window icon was not loaded");
window.UpdateLayout();
if (window.ClientSize.Width != 800 || window.ClientSize.Height != 550 ||
    window.MinWidth != 600 || window.MinHeight != 400)
    throw new Exception($"Unexpected startup window size: {window.ClientSize}");
var toolbar = window.FindControl<Border>("Toolbar")!;
var header = window.FindControl<Border>("Header")!;
var appTitle = window.FindControl<StackPanel>("AppTitle")!;
var tabScroller = window.FindControl<ScrollViewer>("TabScroller")!;
var fileActions = window.FindControl<StackPanel>("FileActions")!;
var inputActions = window.FindControl<StackPanel>("InputActions")!;
var editorActions = window.FindControl<WrapPanel>("EditorActions")!;
Point Position(Control control, Visual ancestor) =>
    control.TranslatePoint(default, ancestor) ?? throw new Exception($"Cannot locate {control.Name}");
double CenterY(Control control, Visual ancestor) => Position(control, ancestor).Y + control.Bounds.Height / 2;
if (Math.Abs(CenterY(appTitle, header) - CenterY(fileActions, header)) > 1 ||
    Math.Abs(CenterY(tabScroller, header) - CenterY(fileActions, header)) > 1)
    throw new Exception("App title, document tabs and file actions are not on the same row");
if (Math.Abs(Position(inputActions, toolbar).X - toolbar.Padding.Left) > 0.1 ||
    Math.Abs(Position(editorActions, toolbar).X + editorActions.Bounds.Width -
             (toolbar.Bounds.Width - toolbar.Padding.Right)) > 0.1 ||
    Math.Abs(CenterY(inputActions, toolbar) - CenterY(window.FindControl<ComboBox>("FontChoice")!, toolbar)) > 3)
    throw new Exception("Toolbar groups are not aligned at startup");

void CheckToolbarFits()
{
    foreach (var button in toolbar.GetVisualDescendants().OfType<Button>())
    {
        var position = button.TranslatePoint(default, toolbar);
        if (position is null || position.Value.X < 0 ||
            position.Value.X + button.Bounds.Width > toolbar.Bounds.Width + 0.1 ||
            position.Value.Y + button.Bounds.Height > toolbar.Bounds.Height + 0.1)
            throw new Exception($"Toolbar button '{button.Content}' is clipped: position {position}, bounds {button.Bounds}, toolbar {toolbar.Bounds}");
    }
}
CheckToolbarFits();
window.Width = 600;
window.UpdateLayout();
CheckToolbarFits();
if (Math.Abs(Position(editorActions, toolbar).X + editorActions.Bounds.Width -
             (toolbar.Bounds.Width - toolbar.Padding.Right)) > 0.1 ||
    Position(editorActions, toolbar).X < Position(inputActions, toolbar).X + inputActions.Bounds.Width ||
    editorActions.Bounds.Height <= window.FindControl<ComboBox>("FontChoice")!.Bounds.Height + 4)
    throw new Exception("Toolbar actions did not wrap on the right at the minimum width");
window.Width = 800;
window.UpdateLayout();
if (screenshotPath is not null)
{
    using var frame = window.CaptureRenderedFrame() ?? throw new Exception("Could not render the window");
    frame.Save(screenshotPath, new PngBitmapEncoderOptions());
}
var tabs = window.FindControl<TabControl>("Documents") ?? throw new Exception("Document tabs not found");
TextBox CurrentEditor() => ((TabItem)tabs.SelectedItem!).Content as TextBox
                           ?? throw new Exception("Editor not found");
string CurrentTabTitle(MainWindow owner)
{
    var documentTabs = owner.FindControl<TabControl>("Documents")!;
    var tabHeaders = owner.FindControl<StackPanel>("TabHeaders")!;
    return (string)((Button)tabHeaders.Children[documentTabs.SelectedIndex]).Content!;
}
var editor = CurrentEditor();
if (editor.Padding.Left < 16 || editor.Padding.Right < 16 || !string.IsNullOrEmpty(editor.PlaceholderText))
    throw new Exception("Editor padding or placeholder is incorrect");
var guideToggle = window.FindControl<Button>("GuideToggle")!;
var guideSidebar = window.FindControl<Border>("GuideSidebar")!;
if (guideSidebar.IsVisible)
    throw new Exception("Quick guide should be hidden at startup");
guideToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
if (!guideSidebar.IsVisible)
    throw new Exception("Quick guide did not open");
window.FindControl<Button>("GuideButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
var guide = window.OwnedWindows.SingleOrDefault() ?? throw new Exception("Keyboard guide did not open");
if (guide.Icon is null)
    throw new Exception("Dialog window icon was not loaded");
var guideContent = (StackPanel)((ScrollViewer)guide.Content!).Content!;
if (!guideContent.Children.OfType<TextBlock>().Any(item => item.Text?.Contains("kh / K → খ") == true))
    throw new Exception("Keyboard guide did not show the mapping");
guide.Close();
Dispatcher.UIThread.RunJobs();
editor.Focus();

Window OpenRename(MainWindow owner)
{
    owner.FindControl<Button>("RenameButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    return owner.OwnedWindows.SingleOrDefault() ?? throw new Exception("Rename dialog did not open");
}

(TextBox Name, TextBlock Error, Button Confirm) RenameControls(Window dialog)
{
    var panel = (StackPanel)dialog.Content!;
    return (panel.Children.OfType<TextBox>().Single(),
        panel.Children.OfType<TextBlock>().Single(item => item.Name == "RenameError"),
        ((StackPanel)panel.Children.Last()).Children.OfType<Button>().Single(item => item.Name == "RenameConfirm"));
}

void ConfirmRename(Window dialog, string name)
{
    var controls = RenameControls(dialog);
    controls.Name.Text = name;
    controls.Confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
}

var untitledRename = OpenRename(window);
foreach (var button in ((StackPanel)((StackPanel)untitledRename.Content!).Children.Last()).Children.OfType<Button>())
{
    if (button.HorizontalContentAlignment != HorizontalAlignment.Center ||
        button.VerticalContentAlignment != VerticalAlignment.Center)
        throw new Exception($"Dialog button '{button.Content}' is not centered");
}
untitledRename.KeyTextInput("My notes");
if (RenameControls(untitledRename).Name.Text != "My notes")
    throw new Exception("Rename input was transliterated or did not replace the selection");
untitledRename.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
Dispatcher.UIThread.RunJobs();
if (CurrentTabTitle(window) != "My notes")
    throw new Exception("Unsaved document title did not change");
var currentDocument = typeof(MainWindow).GetField("_document", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
var suggestedName = typeof(MainWindow).GetMethod("SuggestedFileName", BindingFlags.Static | BindingFlags.NonPublic)!;
if ((string)suggestedName.Invoke(null, [currentDocument])! != "My notes.txt")
    throw new Exception("Unsaved document name was not used as the suggested file name");
untitledRename = OpenRename(window);
ConfirmRename(untitledRename, "My notes.md");
if ((string)suggestedName.Invoke(null, [currentDocument])! != "My notes.md")
    throw new Exception("Suggested file name did not retain the chosen extension");
untitledRename = OpenRename(window);
ConfirmRename(untitledRename, "My notes");
window.KeyPress(Key.F2, RawInputModifiers.None, PhysicalKey.F2, null);
var cancelRename = window.OwnedWindows.SingleOrDefault() ?? throw new Exception("F2 did not open rename");
RenameControls(cancelRename).Name.Text = "Cancelled";
cancelRename.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
Dispatcher.UIThread.RunJobs();
if (window.OwnedWindows.Count != 0 || CurrentTabTitle(window) != "My notes")
    throw new Exception("Cancelling rename changed the title");
editor.Focus();

void Input(string text)
{
    foreach (var character in text)
    {
        var keyName = char.ToUpperInvariant(character).ToString();
        if (Enum.TryParse<Key>(keyName, out var key) &&
            Enum.TryParse<PhysicalKey>(keyName, out var physical))
        {
            var modifiers = char.IsUpper(character) ? RawInputModifiers.Shift : RawInputModifiers.None;
            window.KeyPress(key, modifiers, physical, character.ToString());
            window.KeyTextInput(character.ToString());
            window.KeyRelease(key, modifiers, physical, character.ToString());
            continue;
        }
        window.KeyTextInput(character.ToString());
    }
}

void Expect(string expected, string scenario)
{
    if (editor.Text != expected)
        throw new Exception($"{scenario}: expected '{expected}', got '{editor.Text}'");
}

Input("bangla");
Expect("বাংলা", "Live typing");
Dispatcher.UIThread.RunJobs();
if (window.FindControl<TextBlock>("CountText")!.Text != "1 word · 5 characters")
    throw new Exception("Document statistics did not update");
window.UpdateLayout();
var editorArea = (Grid)tabs.Parent!;
var widthWithGuide = tabs.Bounds.Width;
guideToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
if (guideSidebar.IsVisible)
    throw new Exception("Quick guide did not collapse");
window.UpdateLayout();
if (Math.Abs(tabs.Bounds.X) > 0.1 || Math.Abs(tabs.Bounds.Y) > 0.1 ||
    Math.Abs(tabs.Bounds.Width - editorArea.Bounds.Width) > 0.1 ||
    Math.Abs(tabs.Bounds.Height - editorArea.Bounds.Height) > 0.1 ||
    tabs.Bounds.Width <= widthWithGuide ||
    Math.Abs(editor.Bounds.Width - tabs.Bounds.Width) > 0.1 ||
    Math.Abs(editor.Bounds.Height - tabs.Bounds.Height) > 0.1)
    throw new Exception($"Editor did not fill available space: area {editorArea.Bounds}, tabs {tabs.Bounds}, editor {editor.Bounds}");
guideToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
if (!guideSidebar.IsVisible)
    throw new Exception("Quick guide did not reopen");
window.UpdateLayout();
if (Math.Abs(tabs.Bounds.Width - widthWithGuide) > 0.1)
    throw new Exception("Editor did not make room for the reopened guide");
window.FindControl<Button>("FontLarger")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
if (editor.FontSize != 20 || window.FindControl<TextBlock>("FontSizeText")!.Text != "20 px")
    throw new Exception("Font size stepper did not update");
window.KeyPress(Key.W, RawInputModifiers.Control, PhysicalKey.W, "w");
var closePrompt = window.OwnedWindows.SingleOrDefault()
                  ?? throw new Exception("Closing a dirty tab did not prompt");
foreach (var button in ((StackPanel)((StackPanel)closePrompt.Content!).Children.Last()).Children.OfType<Button>())
{
    if (button.HorizontalContentAlignment != HorizontalAlignment.Center ||
        button.VerticalContentAlignment != VerticalAlignment.Center)
        throw new Exception($"Confirmation button '{button.Content}' is not centered");
}
closePrompt.Close(ConfirmChoice.Cancel);
void RunAutosaveDelay()
{
    var frame = new DispatcherFrame();
    _ = Task.Delay(TimeSpan.FromMilliseconds(2500)).ContinueWith(
        _ => Dispatcher.UIThread.Post(() => frame.Continue = false));
    Dispatcher.UIThread.PushFrame(frame);
}
RunAutosaveDelay();
var draftFiles = Directory.GetFiles(recoveryRoot, "draft-*.txt", SearchOption.AllDirectories);
if (draftFiles.Length != 1 || File.ReadAllText(draftFiles[0]) != "বাংলা")
    throw new Exception($"Untitled document was not autosaved for recovery. Files: {draftFiles.Length}; status: {window.FindControl<TextBlock>("StatusText")?.Text}");
if (tabs.Items.Count != 1)
    throw new Exception("Cancel unexpectedly closed the document");
window.KeyTextInput(" ");
Input("kh");
Expect("বাংলা খ", "Ambiguous sequence");
window.KeyPress(Key.Back, RawInputModifiers.None, PhysicalKey.Backspace, null);
Expect("বাংলা ক", "Backspace reverses composition");
window.KeyPress(Key.Space, RawInputModifiers.Control, PhysicalKey.Space, " ");
window.KeyTextInput("a");
Expect("বাংলা কa", "English mode");
window.KeyPress(Key.Space, RawInputModifiers.Control, PhysicalKey.Space, " ");
window.KeyTextInput("+");
window.KeyTextInput("+");
Expect("বাংলা কa+", "Literal plus");

editor.Clear();
editor.Focus();
Input("R");
Expect("ড়", "Live typing ড় with R");
window.KeyTextInput(" ");
Input("Rh");
Expect("ড় ঢ়", "Live typing ঢ় with Rh");
editor.Clear();
editor.Focus();
Input("HwrDy");
Expect("হৃদয়", "Additional y mapping");
window.KeyTextInput(" ");
Input("mWTYu");
Expect("হৃদয় মৃত্যু", "Additional W and Y mappings");
window.KeyTextInput(" ");
Input("bij+NGn");
Expect("হৃদয় মৃত্যু বিজ্ঞান", "Legacy বিজ্ঞান spelling");
window.KeyTextInput(" ");
Input("rYab");
Expect("হৃদয় মৃত্যু বিজ্ঞান ব়্যাব", "Legacy ব়্যাব spelling");
window.KeyPress(Key.Back, RawInputModifiers.None, PhysicalKey.Backspace, null);
Expect("হৃদয় মৃত্যু বিজ্ঞান র্যা", "Backspace reverses a whole-word exception");

editor.Clear();
editor.Focus();
Input("kh");
window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z");
if (editor.Text == "খ")
    throw new Exception("Undo did not change the text");
window.KeyPress(Key.Y, RawInputModifiers.Control, PhysicalKey.Y, "y");
Expect("খ", "Redo restores the typed text");

window.KeyPress(Key.N, RawInputModifiers.Control, PhysicalKey.N, "n");
if (tabs.Items.Count != 2)
    throw new Exception("New document did not create a tab");
editor = CurrentEditor();
Input("bangla");
Expect("বাংলা", "Second tab typing");
var headers = window.FindControl<StackPanel>("TabHeaders")!;
if (headers.Children.Count != 2)
    throw new Exception("Document headers did not follow new tabs");
Dispatcher.UIThread.RunJobs();
var firstHeader = (Button)headers.Children[0];
var headerPoint = firstHeader.TranslatePoint(new Point(firstHeader.Bounds.Width / 2, firstHeader.Bounds.Height / 2), window)
                  ?? throw new Exception("Cannot locate tab header");
for (var i = 0; i < 2; i++)
{
    window.MouseDown(headerPoint, MouseButton.Left, RawInputModifiers.None);
    window.MouseUp(headerPoint, MouseButton.Left, RawInputModifiers.None);
}
var doubleClickRename = window.OwnedWindows.SingleOrDefault() ?? throw new Exception("Double-click did not open rename");
if (!RenameControls(doubleClickRename).Name.Text!.StartsWith("My notes") || tabs.SelectedIndex != 0)
    throw new Exception("Double-click did not select and rename the requested tab");
doubleClickRename.Close();
Dispatcher.UIThread.RunJobs();
((Button)headers.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
editor = CurrentEditor();
Expect("খ", "First tab preserves its text");
if (!((Button)headers.Children[0]).Classes.Contains("selected") ||
    ((Button)headers.Children[1]).Classes.Contains("selected"))
    throw new Exception("Selected document header did not update");
window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z");
if (editor.Text == "খ")
    throw new Exception("First tab did not preserve its undo history");

editor.Clear();
tabs.SelectedIndex = 1;
editor = CurrentEditor();
editor.Clear();
window.Close();
Directory.Delete(recoveryRoot);

var storeRoot = Path.Combine(Path.GetTempPath(), $"BanglaPad-recovery-{Guid.NewGuid():N}");
var first = new RecoveryStore(storeRoot);
var draftId = Guid.NewGuid();
first.Write(draftId, "বাংলা");
var second = new RecoveryStore(storeRoot);
var activeBatches = second.AcquirePrevious();
if (activeBatches.Count != 0)
    throw new Exception("Recovery must not take drafts from an active session");
first.Dispose();
var recoveredBatches = second.AcquirePrevious();
if (recoveredBatches.Count != 1 || recoveredBatches[0].Paths.Length != 1)
    throw new Exception("Previous draft was not found");
var draftPath = recoveredBatches[0].Paths[0];
if (File.ReadAllText(draftPath) != "বাংলা")
    throw new Exception("Recovered draft text differs from the original");
foreach (var batch in recoveredBatches)
    batch.Dispose();
File.Delete(draftPath);
var oldSession = Path.GetDirectoryName(draftPath)!;
File.Delete(Path.Combine(oldSession, "owner.lock"));
Directory.Delete(oldSession);
second.Dispose();
Directory.Delete(storeRoot);

var restoreRoot = Path.Combine(Path.GetTempPath(), $"BanglaPad-restore-{Guid.NewGuid():N}");
var abandoned = new RecoveryStore(restoreRoot);
abandoned.Write(Guid.NewGuid(), "বাংলা");
abandoned.Dispose();
var restoreWindow = new MainWindow(restoreRoot);
restoreWindow.Show();
var recoveryDialog = restoreWindow.OwnedWindows.SingleOrDefault()
                     ?? throw new Exception("Recovery prompt did not appear");
recoveryDialog.Close(true);
Dispatcher.UIThread.RunJobs();
var restoredTabs = restoreWindow.FindControl<TabControl>("Documents")!;
if (restoredTabs.Items.Count != 2 || ((TextBox)((TabItem)restoredTabs.SelectedItem!).Content!).Text != "বাংলা")
    throw new Exception("Recovery did not open the draft in a new tab");
((TextBox)((TabItem)restoredTabs.SelectedItem!).Content!).Clear();
restoreWindow.Close();
var abandonedSession = Directory.GetDirectories(restoreRoot).Single();
File.Delete(Path.Combine(abandonedSession, "owner.lock"));
Directory.Delete(abandonedSession);
Directory.Delete(restoreRoot);

var saveRoot = Path.Combine(Path.GetTempPath(), $"BanglaPad-save-{Guid.NewGuid():N}");
Directory.CreateDirectory(saveRoot);
var documentPath = Path.Combine(saveRoot, "document.txt");
File.WriteAllText(documentPath, "original");
var saveWindow = new MainWindow(Path.Combine(saveRoot, "recovery"));
saveWindow.Show();
typeof(MainWindow).GetMethod("AddDocument", BindingFlags.Instance | BindingFlags.NonPublic)!
    .Invoke(saveWindow, [documentPath, "original", false]);
var saveTabs = saveWindow.FindControl<TabControl>("Documents")!;
var saveEditor = (TextBox)((TabItem)saveTabs.SelectedItem!).Content!;
saveEditor.Text = "changed";
RunAutosaveDelay();
if (File.ReadAllText(documentPath) != "changed")
    throw new Exception("Named document was not autosaved");
var collisionPath = Path.Combine(saveRoot, "existing.txt");
File.WriteAllText(collisionPath, "do not replace");
saveEditor.Text = "pending edit";
var renameDialog = OpenRename(saveWindow);
ConfirmRename(renameDialog, @"..\escape.txt");
if (!RenameControls(renameDialog).Error.IsVisible || !File.Exists(documentPath))
    throw new Exception("Invalid name was not rejected");
ConfirmRename(renameDialog, "existing.txt");
if (!RenameControls(renameDialog).Error.IsVisible || File.ReadAllText(collisionPath) != "do not replace")
    throw new Exception("Rename replaced an existing file");
ConfirmRename(renameDialog, "renamed.txt");
var renamedPath = Path.Combine(saveRoot, "renamed.txt");
if (saveWindow.OwnedWindows.Count != 0 || File.Exists(documentPath) ||
    File.ReadAllText(renamedPath) != "changed" || saveEditor.Text != "pending edit" ||
    !CurrentTabTitle(saveWindow).StartsWith("renamed.txt"))
    throw new Exception("Rename did not preserve file and pending editor contents");
documentPath = renamedPath;
RunAutosaveDelay();
if (File.ReadAllText(documentPath) != "pending edit")
    throw new Exception("Autosave did not follow the renamed file");
renameDialog = OpenRename(saveWindow);
ConfirmRename(renameDialog, "RENAMED.txt");
var caseRenamedPath = Path.Combine(saveRoot, "RENAMED.txt");
if (saveWindow.OwnedWindows.Count != 0 ||
    !string.Equals(CurrentTabTitle(saveWindow), "RENAMED.txt", StringComparison.Ordinal))
    throw new Exception("Case-only rename did not update the document name");
documentPath = caseRenamedPath;
typeof(MainWindow).GetMethod("AddDocument", BindingFlags.Instance | BindingFlags.NonPublic)!
    .Invoke(saveWindow, [collisionPath, "do not replace", false]);
var saveHeaders = saveWindow.FindControl<StackPanel>("TabHeaders")!;
var savedHeader = (Button)saveHeaders.Children[1];
((MenuItem)savedHeader.ContextMenu!.Items[0]!).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
renameDialog = saveWindow.OwnedWindows.SingleOrDefault() ?? throw new Exception("Tab rename menu did not open");
ConfirmRename(renameDialog, "existing.txt");
if (!RenameControls(renameDialog).Error.Text!.Contains("already open") ||
    File.ReadAllText(collisionPath) != "do not replace")
    throw new Exception("Rename did not reject another open document");
renameDialog.Close();
Dispatcher.UIThread.RunJobs();
var missingPath = Path.Combine(saveRoot, "temporarily-missing.txt");
File.Move(documentPath, missingPath);
renameDialog = OpenRename(saveWindow);
ConfirmRename(renameDialog, "missing-renamed.txt");
if (!RenameControls(renameDialog).Error.Text!.Contains("missing") ||
    File.Exists(Path.Combine(saveRoot, "missing-renamed.txt")))
    throw new Exception("Rename did not reject a missing source");
renameDialog.Close();
Dispatcher.UIThread.RunJobs();
File.Move(missingPath, documentPath);
File.WriteAllText(documentPath, "external change");
saveEditor.Text = "local change";
renameDialog = OpenRename(saveWindow);
ConfirmRename(renameDialog, "external-renamed.txt");
if (!RenameControls(renameDialog).Error.IsVisible || !File.Exists(documentPath) ||
    File.Exists(Path.Combine(saveRoot, "external-renamed.txt")))
    throw new Exception("Rename did not protect an externally changed file");
renameDialog.Close();
Dispatcher.UIThread.RunJobs();
RunAutosaveDelay();
if (File.ReadAllText(documentPath) != "external change" ||
    !saveWindow.FindControl<TextBlock>("StatusText")!.Text!.Contains("changed outside"))
    throw new Exception("An external edit was not protected");
var conflictDrafts = Directory.GetFiles(Path.Combine(saveRoot, "recovery"), "draft-*.txt", SearchOption.AllDirectories);
if (conflictDrafts.Length != 1 || File.ReadAllText(conflictDrafts[0]) != "local change")
    throw new Exception("The unsaved conflicting edit was not backed up for recovery");
saveEditor.Text = "pending edit";
saveWindow.Close();
File.Delete(documentPath);
File.Delete(collisionPath);
Directory.Delete(Path.Combine(saveRoot, "recovery"));
Directory.Delete(saveRoot);
Console.WriteLine("Headless editor and recovery checks passed.");
