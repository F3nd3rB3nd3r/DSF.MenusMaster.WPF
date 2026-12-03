using System.Text.Json;
using DSF.MenusMaster.Core;

internal static class VisualDrawOrderTests
{
    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidDataException(message);
    }

    static void Reject(Action action, string reason)
    {
        try { action(); }
        catch (InvalidDataException ex) when (ex.Message.Contains(reason, StringComparison.Ordinal)) { return; }
        throw new InvalidDataException("Expected draw order rejection: " + reason);
    }

    public static void Run(Func<string, string> locate)
    {
        var source = Package.Open(locate("GUI_FrontEnd(10).fchunk"));
        const int sdf = 0x131A020;
        const string pageName = "DrawOrder";
        var shell = source.Pages.Single(p => p.Sdf == sdf && p.Name == "PC_Reset");
        var library = source.Pages.Single(p => p.Sdf == sdf && p.Name == "BonusContent");
        var home = source.Pages.Single(p => p.Sdf == sdf && p.Name == "Main Menu");
        var spriteStyle = library.Objects.Single(o => o.Name == "Spr.thumbnail_sprite_large_4");
        var textStyle = library.Objects.Single(o => o.Name == "Text.BonusContent_Title");
        var artwork = new VisualToolboxPlacement("sprite", library.Offset, spriteStyle.Offset, spriteStyle.Name, "Artwork", .20f, .32f, null);
        var link = new VisualToolboxPlacement("page", library.Offset, textStyle.Offset, textStyle.Name, "OpenMain", .20f, .32f, "OPEN", home.Offset);
        var revision = source.AppendManagedJournal(source.BuildMenuPageStep(sdf, shell.Offset, pageName, null, artwork, link));
        Page Find(Package p) => p.Pages.Single(p => p.Sdf == sdf && p.Name == pageName);
        var working = Package.Parse(revision.Bytes);
        var page = Find(working);
        var overlay = artwork with { Name = "FocusArtwork" };
        revision = source.AppendManagedJournal(WorkspaceVisualToolbox.Step(working, page, overlay, working.Sha256, true, true, true, true), revision.Journal);
        working = Package.Parse(revision.Bytes);
        page = Find(working);
        var sprite = page.Objects.Single(o => o.Name == overlay.Name);
        var originalArtwork = page.Objects.Single(o => o.Name == artwork.Name);
        var button = working.ReadWorkspaceLogic(sdf, page.Offset).Buttons.Single();
        revision = source.AppendManagedJournal(working.BuildButtonHighlightStep(sdf, page.Offset, button.Offset, sprite.Offset, 50, 1, true), revision.Journal);
        working = Package.Parse(revision.Bytes);
        page = Find(working);
        var info = working.InspectVisualDrawOrder(sdf, page.Offset, sprite.Offset, sprite.Name);
        int earlier = Array.IndexOf(info.Objects, originalArtwork.Offset);
        Check(earlier >= 0 && earlier < info.Index, "The overlapping sprites initially draw in creation order");
        string Step(int index) => JsonSerializer.Serialize(new { structural = new { pid = new { sdf, page = page.Offset },
            @object = sprite.Offset, name = sprite.Name, options = new { op = "reorderDrawV980", index } } });
        Reject(() => source.AppendManagedJournal(Step(info.Index), revision.Journal), "different draw position");
        Reject(() => source.AppendManagedJournal(Step(info.Objects.Length), revision.Journal), "different draw position");

        int[] Draws(Package package)
        {
            var timing = package.ReadAuthoredTiming(sdf, page.Offset);
            var select = timing.Selections.Single(s => s.Button == button.Offset && s.Action == 0);
            return package.PrepareScheduledDrawAudit(sdf, page.Offset, activeScenes: timing.Requests(1, select, .4))
                .Draws.Where(d => d.Object == sprite.Offset || d.Object == originalArtwork.Offset).Select(d => d.Object).Distinct().ToArray();
        }
        var moved = source.AppendManagedJournal(Step(earlier), revision.Journal);
        var after = Package.Parse(moved.Bytes);
        Check(Draws(working).SequenceEqual(new[] { originalArtwork.Offset, sprite.Offset }) &&
            Draws(after).SequenceEqual(new[] { sprite.Offset, originalArtwork.Offset }), "Composed preview draws the selected sprite behind its peer");
        Check(after.ReadStructuralObjectOrder(sdf, page.Offset).SequenceEqual(working.ReadStructuralObjectOrder(sdf, page.Offset)) &&
            JsonSerializer.Serialize(after.ReadRenderScenes(sdf, page.Offset)) == JsonSerializer.Serialize(working.ReadRenderScenes(sdf, page.Offset)) &&
            JsonSerializer.Serialize(after.ReadWorkspaceLogic(sdf, page.Offset).Buttons) == JsonSerializer.Serialize(working.ReadWorkspaceLogic(sdf, page.Offset).Buttons) &&
            after.ReadDirectPageLinks(sdf, page.Offset).SequenceEqual(working.ReadDirectPageLinks(sdf, page.Offset)),
            "Hierarchy, pulse scenes, and native navigation are unchanged");
        Check(after.Directory.SequenceEqual(working.Directory) && moved.Bytes.Length == revision.Bytes.Length &&
            source.ReplayProjectJournal(moved.Journal).Bytes.AsSpan().SequenceEqual(moved.Bytes), "Fixed-footprint change and independent replay");
        Check(source.RestoreManagedHistory(revision.Journal).Bytes.AsSpan().SequenceEqual(revision.Bytes) &&
            source.AppendManagedJournal(Step(info.Index), moved.Journal).Bytes.AsSpan().SequenceEqual(revision.Bytes),
            "Undo and moving forward again restore the original bytes");
        Console.WriteLine($"PASS composed draw order on a pulsing AD page, preserved hierarchy and navigation, and exact replay ({moved.Sha256})");
    }
}
