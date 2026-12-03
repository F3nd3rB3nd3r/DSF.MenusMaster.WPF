using System.Security.Cryptography;
using System.Text.Json;
using DSF.MenusMaster.Core;

internal static class MenuPageCreationTests
{
    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidDataException(message);
    }

    static void Reject(Action action, string reason)
    {
        try { action(); }
        catch (InvalidDataException ex) when (ex.Message.Contains(reason, StringComparison.Ordinal)) { return; }
        throw new InvalidDataException("Expected page creation rejection: " + reason);
    }

    public static void RunFunctionalMenu(Func<string, string> locate)
    {
        var source = Package.Open(locate("GUI_FrontEnd(10).fchunk"));
        const int sdf = 0x131A020;
        const string pageName = "FunctionalMenu";
        var shell = source.Pages.Single(p => p.Sdf == sdf && p.Name == "PC_Reset");
        var home = source.Pages.Single(p => p.Sdf == sdf && p.Name == "Main Menu");
        var bonus = source.Pages.Single(p => p.Sdf == sdf && p.Name == "BonusContent");
        var textStyle = bonus.Objects.Single(o => o.Name == "Text.BonusContent_Title");
        var homeStyle = home.Objects.Single(o => o.Name == "Text.Txt.PC_VersionNumber");
        var backSource = source.Pages.Single(p => p.Sdf == sdf && p.Offset == 5742228);
        var backStyle = backSource.Objects.Single(o => o.Name == "Text.back_prompt");
        var links = new[]
        {
            new VisualToolboxPlacement("page", bonus.Offset, textStyle.Offset, textStyle.Name, "OpenBonus", .18f, .34f, "BONUS", bonus.Offset),
            new VisualToolboxPlacement("page", bonus.Offset, textStyle.Offset, textStyle.Name, "OpenMain", .18f, .49f, "MAIN MENU", home.Offset)
        };
        var back = new VisualToolboxPlacement("back", backSource.Offset, backStyle.Offset, backStyle.Name, "Return", .18f, .86f, "BACK");
        var entry = new MenuPageEntryPlacement(home.Offset,
            new("page", home.Offset, homeStyle.Offset, homeStyle.Name, "OpenFunctionalMenu", .51f, .74f, "FUNCTIONAL MENU"));

        Reject(() => source.BuildFunctionalMenuPageStep(sdf, shell.Offset, pageName, null, null,
            Enumerable.Repeat(links[0], Package.MenuPageChoiceLimit + 1).ToArray(), back, entry), "at most");
        Reject(() => source.BuildFunctionalMenuPageStep(sdf, shell.Offset, pageName, null, null,
            [links[0], links[1] with { Name = "openbonus" }], back, entry), "distinct names");
        Reject(() => source.BuildFunctionalMenuPageStep(sdf, shell.Offset, pageName, null, null, links, back,
            entry with { Button = entry.Button with { Destination = home.Offset } }), "must open the new menu page");
        string step = source.BuildFunctionalMenuPageStep(sdf, shell.Offset, pageName, null, null, links, back, entry);
        var before = source.ReadWorkspaceLogic(sdf, home.Offset);
        var originalDestinations = source.ReadDirectPageLinks(sdf, home.Offset);
        var result = source.AppendManagedJournal(step);
        var after = Package.Parse(result.Bytes);
        AdChannelCatalogTests.CheckRetainedCatalog(source, after);
        var page = after.Pages.Single(p => p.Sdf == sdf && p.Name == pageName);
        Check(result.Transactions == 1 && after.Pages.Count == source.Pages.Count + 1 &&
            page.Objects.Select(o => o.Name).ToHashSet().SetEquals(links.Select(l => l.Name).Append(back.Name)),
            "Native menu and its entrance are one atomic edit");
        var controls = after.ReadWorkspaceLogic(sdf, page.Offset).Buttons;
        Check(controls.Count == 3 && controls.Select(b => b.List).Distinct().Count() == 1 &&
            controls.Select(b => b.Class).SequenceEqual(new[] { "CbuttonPage", "CbuttonPage", "CbuttonBackPage" }) &&
            controls[^1].Visual == page.Objects.Single(o => o.Name == back.Name).Offset,
            "Both choices and the native Back control register on the same input list in order");
        var destinations = after.ReadDirectPageLinks(sdf, page.Offset);
        Check(destinations.Select(l => l.Index).SequenceEqual(new[] { 0, 1 }) &&
            destinations.Select(l => l.Destination).SequenceEqual(new[] { bonus.Name, home.Name }),
            "The two native choices keep distinct destinations and focus indices");
        var newLinks = after.ReadDirectPageLinks(sdf, home.Offset);
        var entrance = newLinks.Single(l => l.Name == WorkspaceVisualToolbox.ControlName(entry.Button.Name));
        Check(destinations.Append(entrance).All(link => after.ReadAdNavigationInspection(link.Sdf, link.Page, link.Button)?.LengthMatches == true),
            "Current registered controls write matching destination metadata");
        Check(entrance.Destination == pageName && newLinks.Where(l => l.Button != entrance.Button).SequenceEqual(originalDestinations),
            "The new entrance points to the created page and existing destinations are preserved");
        var afterHome = after.ReadWorkspaceLogic(sdf, home.Offset);
        Check(afterHome.Buttons.Count == before.Buttons.Count + 1 &&
            JsonSerializer.Serialize(afterHome.Buttons.Where(b => b.Offset != entrance.Button)) == JsonSerializer.Serialize(before.Buttons),
            "Existing entry-page control events and registration are preserved");

        var history = new ManagedJournalHistory();
        history.Push(result.Journal);
        Check(history.CanUndo && history.Target(-1) == null && source.Pages.All(p => p.Name != pageName) &&
            originalDestinations.All(l => l.Name != entrance.Name), "One undo removes the new menu and entry button");
        history.Advance(-1);
        Check(source.RestoreManagedHistory(history.Target(1)!).Bytes.AsSpan().SequenceEqual(result.Bytes) &&
            source.ReplayProjectJournal(result.Journal).Bytes.AsSpan().SequenceEqual(result.Bytes),
            "Redo and independent journal replay restore the complete menu");

        using var stepDoc = JsonDocument.Parse(step);
        var rows = stepDoc.RootElement.GetProperty("sequence").EnumerateArray().ToArray();
        var invalidEntrance = rows[^1].GetProperty("named").EnumerateObject().ToDictionary(p => p.Name, p => p.Value);
        invalidEntrance["sourceObject"] = JsonSerializer.SerializeToElement("Text.MainMenu_StoryMode");
        rows[^1] = JsonSerializer.SerializeToElement(new { named = invalidEntrance });
        var draft = new ManagedPendingEdits(source, null);
        Reject(() => draft.StageAtomicSequence(JsonSerializer.Serialize(new { sequence = rows })), "Atomic operation 5/5 rejected");
        Check(draft.Candidate == null && draft.Steps.Count == 0, "A late entry placement failure rolls back the entire menu");
        Console.WriteLine($"PASS two page choices, native Back, added Main Menu entry, rollback, undo, and replay ({result.Sha256})");
    }

    public static void Run(Func<string, string> locate, string root)
    {
        string sourcePath = locate("GUI_FrontEnd(10).fchunk");
        var source = Package.Open(sourcePath);
        const int sdf = 20029472;
        const string pageName = "V0943_Menu";
        var template = source.Pages.Single(p => p.Sdf == sdf && p.Name == "PC_Reset");
        var main = source.Pages.Single(p => p.Sdf == sdf && p.Name == "Main Menu");
        var bonus = source.Pages.Single(p => p.Sdf == sdf && p.Name == "BonusContent");
        var textStyle = bonus.Objects.Single(o => o.Name == "Text.BonusContent_Title");
        var spriteStyle = bonus.Objects.Single(o => o.Name == "Spr.thumbnail_sprite_large_4");
        var shells = source.ReadMenuPageShells(sdf);
        Check(shells.Any(p => p.Page == template.Offset) && shells.All(p => p.Page != main.Offset),
            "Verified empty-shell discovery");
        var allShells = source.ReadMenuPageShells();
        Check(allShells.Where(p => p.Sdf == sdf).SequenceEqual(shells) &&
            allShells.All(shell => source.Pages.Any(p => p.Sdf == shell.Sdf && p.Offset == shell.Page &&
                p.Version == 173 && p.Objects.Count == 0)), "Discover verified templates from the open package without a page selection");
        var title = new VisualToolboxPlacement("text", bonus.Offset, textStyle.Offset, textStyle.Name, "V0943_Title", .18f, .20f, "CUSTOM MENU");
        var sprite = new VisualToolboxPlacement("sprite", bonus.Offset, spriteStyle.Offset, spriteStyle.Name, "V0943_Sprite", .18f, .40f, null);
        var link = new VisualToolboxPlacement("page", bonus.Offset, textStyle.Offset, textStyle.Name, "V0943_Link", .18f, .72f, "MAIN MENU", main.Offset);

        Reject(() => source.BuildMenuPageStep(sdf, template.Offset, "invalid name", title, sprite, link), "Page name");
        Reject(() => source.BuildMenuPageStep(sdf, template.Offset, "pc_reset", title, sprite, link), "already exists");
        Reject(() => source.BuildMenuPageStep(sdf, template.Offset, pageName, title, sprite with { Name = title.Name.ToLowerInvariant() }, link), "distinct");
        Reject(() => source.BuildMenuPageStep(sdf, template.Offset, pageName, title, sprite, link with { Destination = -1 }), "link destination");
        Reject(() => source.BuildMenuPageStep(sdf, template.Offset, pageName, title, sprite, link with { List = 0 }), "automatic input");
        Reject(() => source.BuildMenuPageStep(sdf, template.Offset, pageName, title, sprite with { SourceName = "No such sprite" }, link), "unambiguous source");
        Reject(() => source.BuildMenuPageStep(sdf, template.Offset, pageName, sprite, null, null), "match its page item");
        string step = source.BuildMenuPageStep(sdf, template.Offset, pageName, title, sprite, link);

        string blankStep = source.BuildMenuPageStep(sdf, template.Offset, pageName, null, null, null);
        var blank = Package.Parse(source.AppendManagedJournal(blankStep).Bytes);
        Check(blank.Pages.Single(p => p.Name == pageName).Objects.Count == 0, "A menu page needs no title, sprite, or link");

        string linkOnlyStep = source.BuildMenuPageStep(sdf, template.Offset, pageName, null, null, link);
        var linkOnly = Package.Parse(source.AppendManagedJournal(linkOnlyStep).Bytes);
        var linkOnlyPage = linkOnly.Pages.Single(p => p.Name == pageName);
        Check(linkOnlyPage.Objects.Single().Name == link.Name &&
            linkOnly.ReadDirectPageLinks(linkOnlyPage.Sdf, linkOnlyPage.Offset).Single().Destination == main.Name,
            "A link can be created without a separate title or sprite");

        var created = source.AppendManagedJournal(step);
        Check(created.Transactions == 1, "The whole menu is one journal transaction");
        var result = Package.Parse(created.Bytes);
        var page = result.Pages.Single(p => p.Name == pageName);
        Check(page.Version == 173 && page.Objects.Count == 3 && result.Pages.Count == source.Pages.Count + 1,
            "AD page inventory");
        Check((page.Background, page.Foreground, page.Cursor) == (template.Background, template.Foreground, template.Cursor),
            "The verified shell supplies its original layers");
        foreach (var placement in new[] { title, sprite, link })
        {
            var visual = page.Objects.Single(o => o.Name == placement.Name);
            Check(visual.Parent == null && visual.StoredText == placement.Text && visual.Pivot is { Length: 8 } &&
                visual.Pivot[6] == placement.X && visual.Pivot[7] == placement.Y, "Stored visual and root position");
            Check(result.InspectResourceFork(page.Sdf, page.Offset, visual.Offset, visual.Name).AuthoredConsumers == 1,
                "Each authored visual owns its resource");
        }
        var spriteObject = page.Objects.Single(o => o.Name == sprite.Name);
        Check(spriteObject.TextureUid != null && spriteObject.TextureUid == spriteStyle.TextureUid, "Selected stock sprite texture binding");
        var navigation = result.ReadDirectPageLinks(page.Sdf, page.Offset).Single();
        Check(navigation.Name == WorkspaceVisualToolbox.ControlName(link.Name) && navigation.Destination == main.Name,
            "Registered page link reaches the intended existing menu");
        var control = result.ReadWorkspaceLogic(page.Sdf, page.Offset).Buttons.Single();
        Check(control.Class == "CbuttonPage" && control.Visual == page.Objects.Single(o => o.Name == link.Name).Offset,
            "Native control belongs to the new page visual");

        var titleObject = page.Objects.Single(o => o.Name == title.Name);
        string delete = JsonSerializer.Serialize(new { structural = new { pid = new { sdf = page.Sdf, page = page.Offset },
            @object = titleObject.Offset, name = titleObject.Name, options = new { op = "deleteHierarchy" } } });
        var removed = Package.Parse(source.AppendManagedJournal(delete, created.Journal).Bytes);
        var remainingPage = removed.Pages.Single(p => p.Name == pageName);
        Check(remainingPage.Objects.Select(o => o.Name).ToHashSet().SetEquals([sprite.Name, link.Name]) &&
            removed.ReadDirectPageLinks(remainingPage.Sdf, remainingPage.Offset).Single().Destination == main.Name,
            "Deleting the selected title preserves the sprite and native link");

        var history = new ManagedJournalHistory();
        history.Push(created.Journal);
        Check(history.CanUndo && history.Target(-1) == null && source.Pages.All(p => p.Name != pageName),
            "One undo chooses the original revision");
        history.Advance(-1);
        var redo = source.RestoreManagedHistory(history.Target(1)!);
        Check(redo.Bytes.AsSpan().SequenceEqual(created.Bytes), "Redo restores the entire authored page");
        history.Advance(1);
        Check(history.CanUndo && !history.CanRedo, "History cursor after redo");

        var draft = new ManagedPendingEdits(source, null);
        var staged = draft.StageAtomicSequence(step);
        Check(draft.Steps.Count == 4 && draft.IsAtomic && staged.Transactions == 1 &&
            staged.Bytes.AsSpan().SequenceEqual(created.Bytes), "Advanced queue groups validated rows as one transaction");
        using var stepDoc = JsonDocument.Parse(step);
        var rows = stepDoc.RootElement.GetProperty("sequence").EnumerateArray().Select(e => e.Clone()).ToList();
        rows.Add(rows[^1]);
        var invalid = JsonSerializer.Serialize(new { sequence = rows });
        var failedDraft = new ManagedPendingEdits(source, null);
        Reject(() => failedDraft.StageAtomicSequence(invalid), "Atomic operation 5/5 rejected");
        Check(failedDraft.Candidate == null && failedDraft.Steps.Count == 0, "A late failure leaves no partial page or draft rows");

        string output = Path.Combine(root, "build", "menu-page-check", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(output);
        string fchunk = Path.Combine(output, "menu.fchunk"), journal = Path.Combine(output, "menu.project.json");
        try
        {
            VerifiedProjectPublication.Publish(source, created.Journal, created.Bytes, fchunk, journal);
            Check(File.ReadAllBytes(fchunk).AsSpan().SequenceEqual(created.Bytes) && File.ReadAllText(journal) == created.Journal,
                "Independent replay and verified package/journal export");
            using var sourceFile = File.OpenRead(sourcePath);
            Check(Convert.ToHexStringLower(SHA256.HashData(sourceFile)) == source.Sha256, "The source fixture remains byte-exact");
        }
        finally
        {
            File.Delete(fchunk);
            File.Delete(journal);
            Directory.Delete(output);
        }
        Console.WriteLine($"PASS starter menu page, private visuals, native page link, atomic rollback, undo/redo and verified export ({created.Sha256})");
    }
}
