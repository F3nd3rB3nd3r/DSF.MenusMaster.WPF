using System.Security.Cryptography;
using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record SavedProjectJournal(string Text, string OriginalSha, int OriginalBytes);

public sealed partial class Package
{
    public SavedProjectJournal? ReadSavedProjectSidecar(string packagePath)
    {
        string path = packagePath + ".project.json";
        FileStream stream;
        try { stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read); }
        catch (FileNotFoundException) { return null; }
        using var reader = new StreamReader(stream);
        Need(stream.Length is > 0 and <= 4 * 1024 * 1024, "Saved project journal size is outside the supported range.");
        string text = reader.ReadToEnd();
        using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { MaxDepth = 48 });
        var journal = doc.RootElement;
        Fields(journal, "format", "originalSha", "originalBytes", "steps");
        Need(Str(journal, "format") is "DSF-MM-PC-225" or "DSF-MM-PC-WPF-PROOF-1", "Unsupported saved project journal format.");
        string source = Str(journal, "originalSha");
        int size = Num(journal, "originalBytes");
        Need((OriginalHashes.Contains(source) || source == SplitScreenOriginalSha) && size is >= 16 and <= 128 * 1024 * 1024,
            "The saved project does not identify a supported authenticated original.");
        var steps = journal.GetProperty("steps");
        int transactionLimit = JournalTransactionLimitFor(source);
        Need(steps.ValueKind == JsonValueKind.Array && steps.GetArrayLength() >= 1 && steps.GetArrayLength() <= transactionLimit,
            "Invalid saved project transaction count.");
        var last = steps[steps.GetArrayLength() - 1];
        Fields(last, "step", "inputSha", "outputSha", "outputBytes");
        Need(Str(last, "outputSha") == Sha256 && Num(last, "outputBytes") == Bytes,
            "The project journal describes a different exported package. Open the matching pair.");
        return new(text, source, size);
    }

    public static string? FindSavedProjectOriginal(string packagePath, SavedProjectJournal journal,
        IEnumerable<string> knownOriginalPaths, IEnumerable<string> installationRoots)
    {
        string extension = Path.GetExtension(packagePath);
        var checkedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Path.GetFullPath(packagePath) };
        foreach (string path in knownOriginalPaths.Take(32))
            if (Matches(path)) return path;

        var directories = new List<string> { Path.GetDirectoryName(Path.GetFullPath(packagePath))! };
        foreach (string root in installationRoots.Where(Path.IsPathFullyQualified).Distinct(StringComparer.OrdinalIgnoreCase).Take(4))
        {
            directories.Add(Path.Combine(root, "media"));
            directories.Add(Path.Combine(root, "Install"));
            directories.Add(root);
        }
        foreach (string directory in directories.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var location = new DirectoryInfo(directory);
                if (!location.Exists || (location.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                var matchingSize = location.EnumerateFiles().Take(513)
                    .Where(f => string.Equals(f.Extension, extension, StringComparison.OrdinalIgnoreCase) &&
                        (f.Attributes & FileAttributes.ReparsePoint) == 0 && f.Length == journal.OriginalBytes)
                    .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).Take(24);
                foreach (var file in matchingSize)
                    if (Matches(file.FullName)) return file.FullName;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        }
        return null;

        bool Matches(string path)
        {
            try
            {
                if (!Path.IsPathFullyQualified(path) || !string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase) ||
                    !checkedPaths.Add(Path.GetFullPath(path))) return false;
                using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                return stream.Length == journal.OriginalBytes &&
                    Convert.ToHexStringLower(SHA256.HashData(stream)).Equals(journal.OriginalSha, StringComparison.Ordinal);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
        }
    }

    public JournalReplayResult RestoreSavedProject(Package exported, SavedProjectJournal journal)
    {
        Need(IsAuthenticatedJournalSource && Sha256 == journal.OriginalSha && Bytes == journal.OriginalBytes,
            "This file is not the exact authenticated original required by the saved project.");
        var result = RestoreManagedJournal(journal.Text);
        Need(result.Bytes.AsSpan().SequenceEqual(exported.data), "Replayed bytes do not match the selected export.");
        return result;
    }
}
