using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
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
if (screenshotPath is not null)
{
    using var frame = window.CaptureRenderedFrame() ?? throw new Exception("Could not render the window");
    frame.Save(screenshotPath, new PngBitmapEncoderOptions());
}
var tabs = window.FindControl<TabControl>("Documents") ?? throw new Exception("Document tabs not found");
TextBox CurrentEditor() => ((TabItem)tabs.SelectedItem!).Content as TextBox
                           ?? throw new Exception("Editor not found");
var editor = CurrentEditor();
window.FindControl<Button>("GuideButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
var guide = window.OwnedWindows.SingleOrDefault() ?? throw new Exception("Keyboard guide did not open");
var guideContent = (StackPanel)((ScrollViewer)guide.Content!).Content!;
if (!guideContent.Children.OfType<TextBlock>().Any(item => item.Text?.Contains("kh / K → খ") == true))
    throw new Exception("Keyboard guide did not show the mapping");
guide.Close();
Dispatcher.UIThread.RunJobs();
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
var guideToggle = window.FindControl<Button>("GuideToggle")!;
var guideSidebar = window.FindControl<Border>("GuideSidebar")!;
guideToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
if (guideSidebar.IsVisible)
    throw new Exception("Quick guide did not collapse");
guideToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
if (!guideSidebar.IsVisible)
    throw new Exception("Quick guide did not reopen");
window.FindControl<Button>("FontLarger")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
if (editor.FontSize != 20 || window.FindControl<TextBlock>("FontSizeText")!.Text != "20 px")
    throw new Exception("Font size stepper did not update");
window.KeyPress(Key.W, RawInputModifiers.Control, PhysicalKey.W, "w");
var closePrompt = window.OwnedWindows.SingleOrDefault()
                  ?? throw new Exception("Closing a dirty tab did not prompt");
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
File.WriteAllText(documentPath, "external change");
saveEditor.Text = "local change";
RunAutosaveDelay();
if (File.ReadAllText(documentPath) != "external change" ||
    !saveWindow.FindControl<TextBlock>("StatusText")!.Text!.Contains("changed outside"))
    throw new Exception("An external edit was not protected");
var conflictDrafts = Directory.GetFiles(Path.Combine(saveRoot, "recovery"), "draft-*.txt", SearchOption.AllDirectories);
if (conflictDrafts.Length != 1 || File.ReadAllText(conflictDrafts[0]) != "local change")
    throw new Exception("The unsaved conflicting edit was not backed up for recovery");
saveEditor.Text = "changed";
saveWindow.Close();
File.Delete(documentPath);
Directory.Delete(Path.Combine(saveRoot, "recovery"));
Directory.Delete(saveRoot);
Console.WriteLine("Headless editor and recovery checks passed.");
