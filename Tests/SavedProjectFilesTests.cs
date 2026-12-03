using System.Text.Json.Nodes;
using DSF.MenusMaster.Core;

internal static class SavedProjectFilesTests
{
    public static void Run(Func<string, string> locate, string root)
    {
        string fixture = locate("GUI_FrontEnd(10).fchunk");
        string wrongPath = locate("GUI_Online(3).fchunk");
        var source = Package.Open(fixture);
        const int sdf = 0x131A020;
        var shell = source.Pages.Single(page => page.Sdf == sdf && page.Name == "PC_Reset");
        string firstStep = source.BuildMenuPageStep(sdf, shell.Offset, "SavedProjectPage", null, null, null);
        var first = source.AppendManagedJournal(firstStep);

        string folder = Path.Combine(root, "build", "saved-project-check", Guid.NewGuid().ToString("N"));
        string game = Path.Combine(folder, "Game"), media = Path.Combine(game, "media");
        Directory.CreateDirectory(media);
        string exportedPath = Path.Combine(folder, "Saved Menu.fchunk"), journalPath = exportedPath + ".project.json";
        string siblingPath = Path.Combine(folder, "Retail Copy.fchunk"), gamePath = Path.Combine(media, "GUI_FrontEnd.fchunk");
        try
        {
            VerifiedProjectPublication.Publish(source, first.Journal, first.Bytes, exportedPath, journalPath);
            var exported = Package.Open(exportedPath);
            Check(!exported.IsAuthenticatedJournalSource && exported.Pages.Any(page => page.Name == "SavedProjectPage"),
                "The saved menu is inspectable without trusting its bytes for editing");
            Reject(() => exported.AppendManagedJournal(firstStep), "requires the original authenticated package");
            var journal = exported.ReadSavedProjectSidecar(exportedPath) ?? throw new InvalidDataException("Saved sidecar missing");
            Check(journal.Text == first.Journal && journal.OriginalSha == source.Sha256 && journal.OriginalBytes == source.Bytes,
                "The actual published pair identifies the authenticated source and preserves the exact journal text");
            Check(Package.FindSavedProjectOriginal(exportedPath, journal, [wrongPath], []) == null,
                "Original lookup cannot substitute another authenticated stock package");
            var wrong = Package.Open(wrongPath);
            Reject(() => wrong.RestoreSavedProject(exported, journal), "exact authenticated original");
            Reject(() => wrong.ReadSavedProjectSidecar(exportedPath), "different exported package");

            File.Copy(fixture, siblingPath);
            Check(Package.FindSavedProjectOriginal(exportedPath, journal, [wrongPath], []) == siblingPath,
                "Locate a renamed sibling original by its exact hash");
            File.Move(siblingPath, gamePath);
            Check(Package.FindSavedProjectOriginal(exportedPath, journal, [gamePath], []) == gamePath &&
                Package.FindSavedProjectOriginal(exportedPath, journal, [], [game]) == gamePath,
                "Locate the exact original from a remembered path or configured installation");
            var reopenedSource = Package.Open(gamePath);
            var revision = reopenedSource.RestoreSavedProject(exported, journal);
            Check(revision.Transactions == 1 && revision.Bytes.AsSpan().SequenceEqual(first.Bytes),
                "Fresh replay reproduces every byte of the selected export");
            string secondStep = exported.BuildMenuPageStep(sdf, exported.Pages.Single(page => page.Sdf == sdf && page.Name == shell.Name).Offset,
                "ContinuedProjectPage", null, null, null);
            var next = reopenedSource.AppendManagedJournal(secondStep, journal.Text);
            Check(next.Transactions == 2 && next.Timing?.ReusedPredecessor == true &&
                reopenedSource.RestoreManagedHistory(journal.Text).Bytes.AsSpan().SequenceEqual(first.Bytes),
                "Continue editing with the verified prefix and restore the saved revision for undo");
            VerifiedProjectPublication.Publish(reopenedSource, next.Journal, next.Bytes, exportedPath, journalPath);
            var updated = Package.Open(exportedPath);
            var updatedJournal = updated.ReadSavedProjectSidecar(exportedPath) ?? throw new InvalidDataException("Updated sidecar missing");
            Check(updated.Pages.Any(page => page.Name == "ContinuedProjectPage") && updatedJournal.Text == next.Journal,
                "Save the continued edit as a matching pair");
            Reject(() => exported.ReadSavedProjectSidecar(exportedPath), "different exported package");

            var tampered = JsonNode.Parse(updatedJournal.Text)!;
            tampered["steps"]![1]!["inputSha"] = new string('0', 64);
            File.WriteAllText(journalPath, tampered.ToJsonString());
            var broken = updated.ReadSavedProjectSidecar(exportedPath) ?? throw new InvalidDataException("Tampered sidecar missing");
            Reject(() => reopenedSource.RestoreSavedProject(updated, broken), "Invalid journal chain");
            File.Delete(journalPath);
            Check(updated.ReadSavedProjectSidecar(exportedPath) == null, "Missing companion leaves the menu inspectable only");
            Check(Package.Open(gamePath).Sha256 == source.Sha256, "The original package was never changed");
        }
        finally
        {
            foreach (string path in new[] { journalPath, exportedPath, siblingPath, gamePath }) File.Delete(path);
            Directory.Delete(media);
            Directory.Delete(game);
            Directory.Delete(folder);
        }
    }

    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidDataException(message);
    }

    static void Reject(Action action, string message)
    {
        try { action(); }
        catch (InvalidDataException ex) when (ex.Message.Contains(message, StringComparison.Ordinal)) { return; }
        throw new InvalidDataException("Expected rejection: " + message);
    }
}
