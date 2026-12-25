using System.Text;

namespace BanglaPad;

internal sealed class RecoveryStore : IDisposable
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly string _root;
    private readonly string _directory;
    private readonly FileStream _lock;

    public RecoveryStore(string root)
    {
        _root = root;
        Directory.CreateDirectory(root);
        _directory = Path.Combine(root, $"session-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_directory);
        _lock = new FileStream(Path.Combine(_directory, "owner.lock"), FileMode.CreateNew,
            FileAccess.ReadWrite, FileShare.None);
    }

    public void Write(Guid id, string text)
    {
        var path = GetPath(id);
        var temporaryPath = Path.Combine(_directory, $"write-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, text, Utf8);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    public void Delete(Guid id)
    {
        var path = GetPath(id);
        if (File.Exists(path))
            File.Delete(path);
    }

    public List<RecoveryBatch> AcquirePrevious()
    {
        var batches = new List<RecoveryBatch>();
        var completed = false;
        try
        {
            foreach (var directory in Directory.EnumerateDirectories(_root, "session-*"))
            {
                if (string.Equals(directory, _directory, StringComparison.OrdinalIgnoreCase))
                    continue;
                FileStream owner;
                try
                {
                    owner = new FileStream(Path.Combine(directory, "owner.lock"), FileMode.OpenOrCreate,
                        FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException ex) when ((ex.HResult & 0xffff) is 11 or 32 or 33)
                {
                    continue;
                }

                var retained = false;
                try
                {
                    var drafts = Directory.GetFiles(directory, "draft-*.txt");
                    if (drafts.Length > 0)
                    {
                        batches.Add(new RecoveryBatch(owner, drafts));
                        retained = true;
                    }
                }
                finally
                {
                    if (!retained)
                        owner.Dispose();
                }
            }
            completed = true;
            return batches;
        }
        finally
        {
            if (!completed)
                foreach (var batch in batches)
                    batch.Dispose();
        }
    }

    private string GetPath(Guid id) => Path.Combine(_directory, $"draft-{id:N}.txt");

    public void Dispose()
    {
        _lock.Dispose();
        File.Delete(Path.Combine(_directory, "owner.lock"));
        if (!Directory.EnumerateFileSystemEntries(_directory).Any())
            Directory.Delete(_directory);
    }
}

internal sealed class RecoveryBatch(FileStream owner, string[] paths) : IDisposable
{
    public string[] Paths { get; } = paths;
    public void Dispose() => owner.Dispose();
}
