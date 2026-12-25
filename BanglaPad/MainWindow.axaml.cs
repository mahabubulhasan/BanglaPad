using System.Diagnostics;
using System.Text;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using BanglaPad.Core;

namespace BanglaPad;

public partial class MainWindow : Window
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly FilePickerFileType TextFile = new("Text files") { Patterns = ["*.txt"] };
    private readonly List<Document> _documents = [];
    private RecoveryStore? _recovery;
    private Document? _document;
    private string _composition = "";
    private int _compositionStart;
    private int _compositionLength;
    private bool _banglaMode = true;
    private bool _banglaDigits;
    private bool _closing;

    private sealed class Document
    {
        public required TextBox Editor { get; init; }
        public required TabItem Tab { get; init; }
        public required Button Header { get; init; }
        public DispatcherTimer Timer { get; } = new() { Interval = TimeSpan.FromSeconds(2) };
        public string? Path { get; set; }
        public string UntitledName { get; set; } = "Untitled";
        public string SavedText { get; set; } = "";
        public Guid RecoveryId { get; } = Guid.NewGuid();
        public bool IsDirty => (Editor.Text ?? "") != SavedText;
    }

    private TextBox Editor => _document!.Editor;
    private DispatcherTimer _autosaveTimer => _document!.Timer;
    private string? _path { get => _document!.Path; set => _document!.Path = value; }
    private string _savedText { get => _document!.SavedText; set => _document!.SavedText = value; }

    public MainWindow() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BanglaPad", "Recovery"))
    {
    }

    public MainWindow(string recoveryRoot)
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, Window_KeyDown, RoutingStrategies.Tunnel);
        Closing += Window_Closing;
        Opened += Window_Opened;
        Closed += Window_Closed;
        AddDocument();
        try
        {
            _recovery = new RecoveryStore(recoveryRoot);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = $"Draft recovery unavailable: {ex.Message}";
        }
    }

    private bool IsDirty => (Editor.Text ?? "") != _savedText;

    private Document AddDocument(string? path = null, string text = "", bool recovered = false)
    {
        var editor = new TextBox { Name = "Editor", Text = text };
        editor.Classes.Add("editor");
        editor.AddHandler(TextInputEvent, Editor_TextInput, RoutingStrategies.Tunnel);
        editor.AddHandler(KeyDownEvent, Editor_KeyDown, RoutingStrategies.Tunnel);
        editor.TextChanged += Editor_TextChanged;
        var tab = new TabItem { Content = editor, Focusable = false, IsHitTestVisible = false };
        var header = new Button();
        header.Classes.Add("document-tab");
        var document = new Document
        {
            Editor = editor, Tab = tab, Header = header, Path = path, SavedText = recovered ? "" : text
        };
        header.Click += (_, _) =>
        {
            Documents.SelectedItem = document.Tab;
            document.Editor.Focus();
        };
        header.DoubleTapped += async (_, e) =>
        {
            e.Handled = true;
            Documents.SelectedItem = document.Tab;
            await RenameDocumentAsync(document);
        };
        var rename = new MenuItem { Header = "Rename…" };
        rename.Click += async (_, _) =>
        {
            Documents.SelectedItem = document.Tab;
            await RenameDocumentAsync(document);
        };
        header.ContextMenu = new ContextMenu { Items = { rename } };
        document.Timer.Tick += (_, _) => AutosaveDocument(document);
        _documents.Add(document);
        UpdateTab(document);
        TabHeaders.Children.Add(header);
        Documents.Items.Add(tab);
        Documents.SelectedItem = tab;
        SelectDocument(document);
        editor.Focus();
        return document;
    }

    private void SelectDocument(Document document)
    {
        if (ReferenceEquals(_document, document))
            return;
        _document = document;
        ResetComposition();
        FontChoice_SelectionChanged(null, null!);
        foreach (var item in _documents)
            item.Header.Classes.Set("selected", ReferenceEquals(item, document));
        UpdateDocumentDisplay();
        document.Editor.Focus();
    }

    private void Documents_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, Documents))
            return;
        var document = _documents.FirstOrDefault(item => ReferenceEquals(item.Tab, Documents.SelectedItem));
        if (document is not null)
            SelectDocument(document);
    }

    private void Editor_TextInput(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text))
            return;

        if (_banglaMode && e.Text.Length == 1 && PhoneticConverter.IsPhoneticCharacter(e.Text[0]))
        {
            if (!CompositionIsCurrent())
            {
                _composition = "";
                _compositionStart = Math.Min(Editor.SelectionStart, Editor.SelectionEnd);
                _compositionLength = Math.Abs(Editor.SelectionEnd - Editor.SelectionStart);
            }

            _composition += e.Text;
            ReplaceComposition(PhoneticConverter.Convert(_composition));
            e.Handled = true;
            return;
        }

        ResetComposition();
        if (_banglaMode && _banglaDigits && e.Text.Length == 1 && char.IsAsciiDigit(e.Text[0]))
        {
            Editor.SelectedText = ((char)('০' + e.Text[0] - '0')).ToString();
            e.Handled = true;
        }
    }

    private void Editor_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Back && e.KeyModifiers == KeyModifiers.None &&
            _composition.Length > 0 && CompositionIsCurrent())
        {
            _composition = _composition[..^1];
            ReplaceComposition(PhoneticConverter.Convert(_composition));
            if (_composition.Length == 0)
                ResetComposition();
            e.Handled = true;
        }
        else if (e.Key is Key.Back or Key.Left or Key.Right or Key.Up or Key.Down or Key.Home or Key.End
                 or Key.PageUp or Key.PageDown or Key.Delete or Key.Enter or Key.Tab ||
                 e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            ResetComposition();
        }
    }

    private bool CompositionIsCurrent() =>
        _composition.Length > 0 &&
        Editor.SelectionStart == Editor.SelectionEnd &&
        Editor.CaretIndex == _compositionStart + _compositionLength &&
        _compositionStart >= 0 &&
        _compositionStart + _compositionLength <= (Editor.Text?.Length ?? 0) &&
        (Editor.Text ?? "").Substring(_compositionStart, _compositionLength) == PhoneticConverter.Convert(_composition);

    private void ReplaceComposition(string replacement)
    {
        Editor.SelectionStart = _compositionStart;
        Editor.SelectionEnd = _compositionStart + _compositionLength;
        Editor.SelectedText = replacement;
        _compositionLength = replacement.Length;
        Editor.CaretIndex = _compositionStart + _compositionLength;
        Editor.SelectionStart = Editor.SelectionEnd = Editor.CaretIndex;
    }

    private void ResetComposition()
    {
        _composition = "";
        _compositionLength = 0;
    }

    private void ResumeAutosave()
    {
        if (IsDirty || _path is null)
            _autosaveTimer.Start();
    }

    private void Editor_TextChanged(object? sender, TextChangedEventArgs e)
    {
        var document = _documents.FirstOrDefault(item => ReferenceEquals(item.Editor, sender));
        if (document is null)
            return;
        UpdateTab(document);
        if (ReferenceEquals(document, _document))
            UpdateDocumentDisplay();
        if (document.Path is null || document.IsDirty)
        {
            document.Timer.Stop();
            document.Timer.Start();
        }
    }

    private static void UpdateTab(Document document)
    {
        var title = DocumentName(document)
                    + (document.IsDirty ? " •" : "");
        document.Tab.Header = title;
        document.Header.Content = title;
        ToolTip.SetTip(document.Header, document.Path ?? $"{document.UntitledName} (unsaved document)");
    }

    private static string DocumentName(Document document) =>
        document.Path is null ? document.UntitledName : Path.GetFileName(document.Path);

    private static string SuggestedFileName(Document document)
    {
        var name = DocumentName(document);
        return document.Path is null && !Path.HasExtension(name) ? name + ".txt" : name;
    }

    private void UpdateDocumentDisplay()
    {
        UpdateTab(_document!);
        var name = DocumentName(_document!);
        var text = Editor.Text ?? "";
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        CountText.Text = $"{words:N0} {(words == 1 ? "word" : "words")} · " +
                         $"{text.Length:N0} {(text.Length == 1 ? "character" : "characters")}";
        FontSizeText.Text = $"{Editor.FontSize:0} px";
        Title = $"{name}{(IsDirty ? " *" : "")} — Bangla Pad";
    }

    private void AutosaveDocument(Document document)
    {
        document.Timer.Stop();
        if (document.Path is null)
        {
            if (_recovery is null)
                return;
            try
            {
                if (document.IsDirty)
                {
                    _recovery.Write(document.RecoveryId, document.Editor.Text ?? "");
                    StatusText.Text = "Untitled draft saved for recovery";
                }
                else
                    _recovery.Delete(document.RecoveryId);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or EncoderFallbackException)
            {
                StatusText.Text = $"Could not save draft recovery: {ex.Message}";
            }
        }
        else if (document.IsDirty &&
            SaveToPath(document.Path, checkExisting: true, document))
            StatusText.Text = $"Autosaved {Path.GetFileName(document.Path)}";
    }

    private bool SaveToPath(string path, bool checkExisting, Document? document = null)
    {
        document ??= _document!;
        var tempPath = Path.Combine(Path.GetDirectoryName(path)!, $".banglapad-{Guid.NewGuid():N}.tmp");
        try
        {
            if (checkExisting && (!File.Exists(path) || File.ReadAllText(path, Utf8) != document.SavedText))
            {
                ReportSaveFailure(document,
                    $"{Path.GetFileName(path)} changed outside Bangla Pad. Use Save as to avoid overwriting it.");
                return false;
            }

            var text = document.Editor.Text ?? "";
            File.WriteAllText(tempPath, text, Utf8);
            File.Move(tempPath, path, overwrite: true);
            document.Path = path;
            document.SavedText = text;
            UpdateTab(document);
            if (ReferenceEquals(document, _document))
                UpdateDocumentDisplay();
            StatusText.Text = "Saved";
            ClearRecovery(document);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException or EncoderFallbackException)
        {
            ReportSaveFailure(document, $"Could not save: {ex.Message}");
            return false;
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); }
                catch (IOException ex) { StatusText.Text = $"Could not remove temporary file: {ex.Message}"; }
                catch (UnauthorizedAccessException ex) { StatusText.Text = $"Could not remove temporary file: {ex.Message}"; }
            }
        }
    }

    private void ReportSaveFailure(Document document, string message)
    {
        StatusText.Text = message;
        if (_recovery is null || !document.IsDirty)
            return;
        try
        {
            _recovery.Write(document.RecoveryId, document.Editor.Text ?? "");
            StatusText.Text = $"{message} A recovery copy was saved.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or EncoderFallbackException)
        {
            StatusText.Text = $"{message} Recovery also failed: {ex.Message}";
        }
    }

    private async Task<bool> SaveAsync(bool saveAs)
    {
        _autosaveTimer.Stop();
        if (_path is not null && !saveAs)
            return !IsDirty || SaveToPath(_path, checkExisting: true);

        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save your document",
            SuggestedFileName = SuggestedFileName(_document!),
            DefaultExtension = "txt",
            FileTypeChoices = [TextFile]
        });
        if (file is null)
        {
            ResumeAutosave();
            return false;
        }

        var path = file.TryGetLocalPath();
        if (path is null)
        {
            StatusText.Text = "Only local files are supported.";
            ResumeAutosave();
            return false;
        }
        if (_documents.Any(document => !ReferenceEquals(document, _document) &&
                                       string.Equals(path, document.Path, StringComparison.OrdinalIgnoreCase)))
        {
            StatusText.Text = "That file is already open in another tab.";
            ResumeAutosave();
            return false;
        }
        return SaveToPath(path, checkExisting: string.Equals(path, _path, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<bool> ConfirmDiscardAsync()
    {
        _autosaveTimer.Stop();
        if (!IsDirty)
            return true;

        var answer = await new ConfirmWindow().ShowDialog<ConfirmChoice>(this);
        var confirmed = answer switch
        {
            ConfirmChoice.Save => await SaveAsync(false),
            ConfirmChoice.Discard => true,
            _ => false
        };
        if (!confirmed)
            ResumeAutosave();
        return confirmed;
    }

    private void New_Click(object? sender, RoutedEventArgs e)
    {
        AddDocument();
        StatusText.Text = "New document";
    }

    private async void Open_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open a text document",
                AllowMultiple = false,
                FileTypeFilter = [TextFile, FilePickerFileTypes.All]
            });
            if (files.Count == 0)
                return;

            var path = files[0].TryGetLocalPath();
            if (path is null)
            {
                StatusText.Text = "Only local files are supported.";
                return;
            }

            var existing = _documents.FirstOrDefault(document =>
                string.Equals(path, document.Path, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                Documents.SelectedItem = existing.Tab;
                existing.Editor.Focus();
                return;
            }
            var text = File.ReadAllText(path, Utf8);
            AddDocument(path, text);
            StatusText.Text = "Document opened";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            StatusText.Text = $"Could not open UTF-8 file: {ex.Message}";
        }
    }

    private async void CloseTab_Click(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmDiscardAsync())
            return;
        RemoveDocument(_document!);
        if (_documents.Count == 0)
            AddDocument();
        else
            Editor.Focus();
    }

    private void RemoveDocument(Document document)
    {
        document.Timer.Stop();
        ClearRecovery(document);
        _documents.Remove(document);
        TabHeaders.Children.Remove(document.Header);
        Documents.Items.Remove(document.Tab);
        if (_documents.Count == 0)
            _document = null;
        else if (ReferenceEquals(_document, document))
        {
            Documents.SelectedItem = _documents[0].Tab;
            SelectDocument(_documents[0]);
        }
    }

    private void ClearRecovery(Document document)
    {
        try
        {
            _recovery?.Delete(document.RecoveryId);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = $"Could not remove draft recovery: {ex.Message}";
        }
    }

    private async void Window_Opened(object? sender, EventArgs e)
    {
        if (_recovery is null)
            return;
        List<RecoveryBatch> batches;
        try
        {
            batches = _recovery.AcquirePrevious();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = $"Could not find recovery drafts: {ex.Message}";
            return;
        }

        try
        {
            var count = batches.Sum(batch => batch.Paths.Length);
            if (count == 0 || !await new RecoveryWindow(count).ShowDialog<bool>(this))
                return;
            foreach (var path in batches.SelectMany(batch => batch.Paths))
            {
                var text = File.ReadAllText(path, Utf8);
                var document = AddDocument(text: text, recovered: true);
                _recovery.Write(document.RecoveryId, text);
                File.Delete(path);
            }
            StatusText.Text = $"Recovered {count} draft(s)";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            StatusText.Text = $"Could not recover draft: {ex.Message}";
        }
        finally
        {
            foreach (var batch in batches)
                batch.Dispose();
        }
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        try
        {
            _recovery?.Dispose();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError($"Could not clean up recovery session: {ex.Message}");
        }
    }

    private async void Save_Click(object? sender, RoutedEventArgs e) => await SaveAsync(false);
    private async void SaveAs_Click(object? sender, RoutedEventArgs e) => await SaveAsync(true);

    private async void Rename_Click(object? sender, RoutedEventArgs e) =>
        await RenameDocumentAsync(_document!);

    private async Task RenameDocumentAsync(Document document)
    {
        ResetComposition();
        await new RenameWindow(DocumentName(document), document.Path is not null,
            name => RenameDocument(document, name)).ShowDialog<bool>(this);
        document.Editor.Focus();
    }

    private string? RenameDocument(Document document, string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.EndsWith(' ') || name.EndsWith('.'))
            return "Enter a valid file name without folder separators or a trailing space or period.";

        if (document.Path is null)
        {
            document.UntitledName = name;
        }
        else
        {
            var oldPath = document.Path;
            var newPath = Path.Combine(Path.GetDirectoryName(oldPath)!, name);
            if (string.Equals(oldPath, newPath, StringComparison.Ordinal))
                return null;
            if (_documents.Any(other => !ReferenceEquals(other, document) &&
                    string.Equals(other.Path, newPath, StringComparison.OrdinalIgnoreCase)))
                return "That file is already open in another tab.";
            try
            {
                if (!File.Exists(oldPath) || File.ReadAllText(oldPath, Utf8) != document.SavedText)
                    return "The file is missing or changed outside Bangla Pad. Use Save as to preserve your changes.";
                File.Move(oldPath, newPath, overwrite: false);
                document.Path = newPath;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException or ArgumentException or NotSupportedException)
            {
                return $"Could not rename: {ex.Message}";
            }
        }

        UpdateTab(document);
        if (ReferenceEquals(document, _document))
            UpdateDocumentDisplay();
        StatusText.Text = "Document renamed";
        return null;
    }

    private void Mode_Click(object? sender, RoutedEventArgs e)
    {
        _banglaMode = !_banglaMode;
        ResetComposition();
        ModeButton.Content = _banglaMode ? "বাংলা  ·  Phonetic" : "English  ·  Direct";
        StatusText.Text = _banglaMode ? "Bangla phonetic typing" : "English typing";
        UpdateDocumentDisplay();
        Editor.Focus();
    }

    private void Digits_Click(object? sender, RoutedEventArgs e)
    {
        _banglaDigits = !_banglaDigits;
        DigitsButton.Content = _banglaDigits ? "১২৩  Numerals" : "123  Numerals";
        StatusText.Text = _banglaDigits ? "Bangla digits enabled in Bangla mode" : "English digits enabled";
        Editor.Focus();
    }

    private void FontSmaller_Click(object? sender, RoutedEventArgs e)
    {
        Editor.FontSize = Math.Max(12, Editor.FontSize - 2);
        FontSizeText.Text = $"{Editor.FontSize:0} px";
    }

    private void FontLarger_Click(object? sender, RoutedEventArgs e)
    {
        Editor.FontSize = Math.Min(64, Editor.FontSize + 2);
        FontSizeText.Text = $"{Editor.FontSize:0} px";
    }
    private void FontChoice_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_document is null)
            return;
        Editor.FontFamily = FontChoice.SelectedIndex == 1
            ? FontFamily.Default
            : new FontFamily("avares://BanglaPad/Assets/Fonts#Noto Sans Bengali");
    }
    private void Find_Click(object? sender, RoutedEventArgs e) { FindPanel.IsVisible = true; FindBox.Focus(); }
    private void CloseFind_Click(object? sender, RoutedEventArgs e) { FindPanel.IsVisible = false; Editor.Focus(); }
    private void GuideToggle_Click(object? sender, RoutedEventArgs e)
    {
        GuideSidebar.IsVisible = !GuideSidebar.IsVisible;
        ToolTip.SetTip(GuideToggle, GuideSidebar.IsVisible ? "Hide quick guide" : "Show quick guide");
    }

    private void FindNext_Click(object? sender, RoutedEventArgs e)
    {
        var term = FindBox.Text ?? "";
        if (term.Length == 0)
        {
            StatusText.Text = "Enter text to find.";
            return;
        }
        var text = Editor.Text ?? "";
        var start = Math.Max(Editor.SelectionStart, Editor.SelectionEnd);
        var index = text.IndexOf(term, start, StringComparison.CurrentCulture);
        if (index < 0 && start > 0)
            index = text.IndexOf(term, StringComparison.CurrentCulture);
        if (index < 0)
        {
            StatusText.Text = "No match found.";
            return;
        }
        ResetComposition();
        Editor.SelectionStart = index;
        Editor.SelectionEnd = index + term.Length;
        Editor.Focus();
        StatusText.Text = "Match found";
    }

    private void Replace_Click(object? sender, RoutedEventArgs e)
    {
        var term = FindBox.Text ?? "";
        if (term.Length == 0)
        {
            StatusText.Text = "Enter text to find.";
            return;
        }
        if (Editor.SelectedText == term)
            Editor.SelectedText = ReplaceBox.Text ?? "";
        FindNext_Click(sender, e);
    }

    private async void Guide_Click(object? sender, RoutedEventArgs e) =>
        await new GuideWindow().ShowDialog(this);

    private void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F2 && e.KeyModifiers == KeyModifiers.None)
        {
            Rename_Click(sender, e);
            e.Handled = true;
            return;
        }
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control))
            return;
        switch (e.Key)
        {
            case Key.Space: Mode_Click(sender, e); break;
            case Key.N: New_Click(sender, e); break;
            case Key.O: Open_Click(sender, e); break;
            case Key.W: CloseTab_Click(sender, e); break;
            case Key.S when e.KeyModifiers.HasFlag(KeyModifiers.Shift): SaveAs_Click(sender, e); break;
            case Key.S: Save_Click(sender, e); break;
            case Key.F: Find_Click(sender, e); break;
            default: return;
        }
        e.Handled = true;
    }

    private async void Window_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (_closing)
            return;
        if (_documents.All(document => !document.IsDirty))
        {
            foreach (var document in _documents)
            {
                document.Timer.Stop();
                ClearRecovery(document);
            }
            return;
        }
        e.Cancel = true;
        foreach (var document in _documents.ToArray())
        {
            Documents.SelectedItem = document.Tab;
            SelectDocument(document);
            if (!await ConfirmDiscardAsync())
                return;
            RemoveDocument(document);
        }
        _closing = true;
        Close();
    }
}
