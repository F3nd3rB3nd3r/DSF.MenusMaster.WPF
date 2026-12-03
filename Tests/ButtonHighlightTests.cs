using System.Text.Json;
using DSF.MenusMaster.Core;

internal static class ButtonHighlightTests
{
    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidDataException(message);
    }

    static void Reject(Action action, string reason)
    {
        try { action(); }
        catch (InvalidDataException ex) when (ex.Message.Contains(reason, StringComparison.Ordinal)) { return; }
        throw new InvalidDataException("Expected highlight rejection: " + reason);
    }

    public static void CheckFocusHandoff(Func<string, string> locate)
    {
        var original = Package.Open(locate("GUI_FrontEnd(10).fchunk"));
        const int sdf = 0x131A020;
        const string pageName = "FocusHandoff";
        var shell = original.Pages.Single(p => p.Sdf == sdf && p.Name == "PC_Reset");
        var library = original.Pages.Single(p => p.Sdf == sdf && p.Name == "BonusContent");
        var home = original.Pages.Single(p => p.Sdf == sdf && p.Name == "Main Menu");
        var spriteStyle = library.Objects.Single(o => o.Name == "Spr.thumbnail_sprite_large_4");
        var textStyle = library.Objects.Single(o => o.Name == "Text.BonusContent_Title");
        VisualToolboxPlacement Artwork(string name, float y) =>
            new("sprite", library.Offset, spriteStyle.Offset, spriteStyle.Name, name, .23f, y, null);
        VisualToolboxPlacement Link(string name, float y, int destination) =>
            new("page", library.Offset, textStyle.Offset, textStyle.Name, name, .23f, y, name, destination);
        var firstSprite = Artwork("FirstArtwork", .32f);
        var secondSprite = Artwork("SecondArtwork", .52f);
        var firstLink = Link("First", .32f, home.Offset);
        var secondLink = Link("Second", .52f, library.Offset);
        var revision = original.AppendManagedJournal(original.BuildMenuPageStep(sdf, shell.Offset, pageName, null, firstSprite, firstLink));
        Page FindPage(Package package) => package.Pages.Single(p => p.Sdf == sdf && p.Name == pageName);
        var current = Package.Parse(revision.Bytes);
        var target = FindPage(current);
        var placements = new[] { secondSprite, secondLink }.Select(placement => JsonSerializer.Deserialize<JsonElement>(
            WorkspaceVisualToolbox.Step(current, target, placement, current.Sha256, true, true, true, true))).ToArray();
        revision = original.AppendManagedJournal(JsonSerializer.Serialize(new { sequence = placements }), revision.Journal);

        foreach (var (link, artwork) in new[] { (firstLink, firstSprite), (secondLink, secondSprite) })
        {
            current = Package.Parse(revision.Bytes);
            target = FindPage(current);
            var button = current.ReadWorkspaceLogic(sdf, target.Offset).Buttons.Single(b => b.Name == WorkspaceVisualToolbox.ControlName(link.Name));
            var visual = target.Objects.Single(o => o.Name == artwork.Name);
            revision = original.AppendManagedJournal(current.BuildButtonHighlightStep(sdf, target.Offset, button.Offset, visual.Offset, 50, 1, true), revision.Journal);
        }

        current = Package.Parse(revision.Bytes);
        target = FindPage(current);
        var logic = current.ReadWorkspaceLogic(sdf, target.Offset);
        Check(logic.Buttons.Count == 2 && logic.Buttons.Select(b => b.List).Distinct().Count() == 1,
            "Both native controls must be focusable on the same input list");
        Check(current.ReadDirectPageLinks(sdf, target.Offset).Select(l => l.Destination).ToHashSet().SetEquals(new[] { home.Name, library.Name }),
            "Both native page destinations are preserved");
        var timeline = current.ReadAuthoredTiming(sdf, target.Offset);
        var scenes = current.ReadRenderScenes(sdf, target.Offset);
        (int Sprite, AuthoredSelection Select, AuthoredSelection Deselect) ReadControl(VisualToolboxPlacement link, VisualToolboxPlacement artwork)
        {
            var button = logic.Buttons.Single(b => b.Name == WorkspaceVisualToolbox.ControlName(link.Name));
            var select = timeline.Selections.Single(s => s.Button == button.Offset && s.Action == 0);
            var deselect = timeline.Selections.Single(s => s.Button == button.Offset && s.Action == 1);
            var stop = button.Events.Single(e => e.EventId == 1).Expressions.Single(e => e.Atoms.Last().Function == "SceneStop");
            Check(stop.Atoms.Where(a => a.Type == 7).Select(a => a.Text).SequenceEqual(new[] { scenes.Single(s => s.Offset == select.Scene).Name, "" }),
                "Each Deselect event stops only its own Select scene");
            return (target.Objects.Single(o => o.Name == artwork.Name).Offset, select, deselect);
        }

        var first = ReadControl(firstLink, firstSprite);
        var second = ReadControl(secondLink, secondSprite);
        Check(new[] { first.Select.Scene, first.Deselect.Scene, second.Select.Scene, second.Deselect.Scene }.Distinct().Count() == 4,
            "Each focus animation has its own scene");
        VerifyHandoff(first, second);
        VerifyHandoff(second, first);

        void VerifyHandoff((int Sprite, AuthoredSelection Select, AuthoredSelection Deselect) outgoing,
            (int Sprite, AuthoredSelection Select, AuthoredSelection Deselect) incoming)
        {
            (int Outgoing, int Incoming) Sample(double frame)
            {
                var requests = timeline.Requests(1).Concat(new[]
                {
                    new SceneRequest(outgoing.Deselect.Scene, Math.Min(frame, outgoing.Deselect.Last)),
                    new SceneRequest(incoming.Select.Scene, frame)
                }).ToArray();
                Check(current.SampleSceneSet(sdf, target.Offset, requests).Sample.Conflicts == 0, "Overlapping focus scenes have disjoint writes");
                var audit = current.PrepareScheduledDrawAudit(sdf, target.Offset, activeScenes: requests);
                int Alpha(int sprite) => (int)audit.Draws.Where(d => d.Object == sprite).SelectMany(d => d.Vertices).Max(v => v.Color >> 24);
                return (Alpha(outgoing.Sprite), Alpha(incoming.Sprite));
            }
            var start = Sample(0);
            var overlap = Sample(5);
            var released = Sample(30);
            Check(overlap.Outgoing > 0 && overlap.Outgoing < start.Outgoing && overlap.Incoming > start.Incoming,
                "Outgoing opacity falls during the same frames that incoming opacity rises");
            Check(released.Outgoing == 0 && released.Incoming > 0, "Outgoing is transparent while the incoming highlight remains active");
        }
        Console.WriteLine($"PASS simultaneous Select and Deselect in both directions, isolated native stop commands, and both page links ({revision.Sha256})");
    }

    public static void Run(Func<string, string> locate)
    {
        var original = Package.Open(locate("GUI_FrontEnd(10).fchunk"));
        const int sdf = 20029472, frames = 8;
        const string pageName = "V0950_Highlight";
        var shell = original.Pages.Single(p => p.Sdf == sdf && p.Name == "PC_Reset");
        var bonus = original.Pages.Single(p => p.Sdf == sdf && p.Name == "BonusContent");
        var home = original.Pages.Single(p => p.Sdf == sdf && p.Name == "Main Menu");
        var spriteStyle = bonus.Objects.Single(o => o.Name == "Spr.thumbnail_sprite_large_4");
        var textStyle = bonus.Objects.Single(o => o.Name == "Text.BonusContent_Title");
        var sprite = new VisualToolboxPlacement("sprite", bonus.Offset, spriteStyle.Offset, spriteStyle.Name, "FocusArtwork", .23f, .32f, null);
        var link = new VisualToolboxPlacement("page", bonus.Offset, textStyle.Offset, textStyle.Name, "FocusLabel", .23f, .32f, "RETURN", home.Offset);
        var prior = original.AppendManagedJournal(original.BuildMenuPageStep(sdf, shell.Offset, pageName, null, sprite, link));
        var before = Package.Parse(prior.Bytes);
        var page = before.Pages.Single(p => p.Name == pageName);
        var highlight = page.Objects.Single(o => o.Name == sprite.Name);
        var button = before.ReadWorkspaceLogic(page.Sdf, page.Offset).Buttons.Single();
        Check(before.ReadButtonHighlightSprites(page.Sdf, page.Offset).Single().Offset == highlight.Offset, "Eligible separate artwork");
        Reject(() => before.BuildButtonHighlightStep(page.Sdf, page.Offset, button.Offset, highlight.Offset, 0, 1), "frames");
        Reject(() => before.BuildButtonHighlightStep(page.Sdf, page.Offset, button.Offset, highlight.Offset, frames, float.NaN), "opacity");
        Reject(() => before.BuildButtonHighlightStep(page.Sdf, page.Offset, button.Offset, button.Visual!.Value, frames, 1), "standalone textured");

        string step = before.BuildButtonHighlightStep(page.Sdf, page.Offset, button.Offset, highlight.Offset, frames, 1);
        var authored = original.AppendManagedJournal(step, prior.Journal);
        Check(authored.Transactions == prior.Transactions + 1, "The complete highlight is one transaction");
        var after = Package.Parse(authored.Bytes);
        var edited = after.Pages.Single(p => p.Name == pageName);
        var artwork = edited.Objects.Single(o => o.Name == sprite.Name);
        var control = after.ReadWorkspaceLogic(edited.Sdf, edited.Offset).Buttons.Single();
        Check(after.ReadDirectPageLinks(edited.Sdf, edited.Offset).Single().Destination == home.Name &&
            artwork.TextureUid == highlight.TextureUid && edited.Objects.Count == page.Objects.Count,
            "Navigation, texture identity and page inventory preserved");
        var timing = after.ReadAuthoredTiming(edited.Sdf, edited.Offset);
        var selection = timing.Selections.Single(s => s.Button == control.Offset && s.Action == 0);
        var deselection = timing.Selections.Single(s => s.Button == control.Offset && s.Action == 1);
        var scenes = after.ReadRenderScenes(edited.Sdf, edited.Offset);
        void CheckTrack(int sceneId, float first, float last)
        {
            var scene = scenes.Single(s => s.Offset == sceneId);
            var track = scene.Tracks.Single(t => t.Object == artwork.Offset && t.Channel == 58);
            Check(track.Keys.Count == 2 && track.Keys[0].Frame == 0 && track.Keys[0].Value == first &&
                track.Keys[1].Frame == frames && track.Keys[1].Value == last, "Linear alpha key endpoints");
            Check(after.ReadPageAnimationCurves(edited.Sdf, edited.Offset).Any(c => c.Track == track.Offset),
                "The generated keyframes are available in the ordinary animation editor");
        }
        CheckTrack(selection.Scene, 0, 1);
        CheckTrack(deselection.Scene, 1, 0);

        int PreviewAlpha(AuthoredSelection? focus = null, double phase = 0)
        {
            var audit = after.PrepareScheduledDrawAudit(edited.Sdf, edited.Offset,
                activeScenes: timing.Requests(1, focus, phase));
            var vertices = audit.Draws.Where(d => d.Object == artwork.Offset).SelectMany(d => d.Vertices).ToArray();
            Check(vertices.Length > 0, "Highlight sprite must have prepared geometry");
            return (int)vertices.Max(v => v.Color >> 24);
        }
        int peak = PreviewAlpha(selection, 1);
        int halfway = PreviewAlpha(selection, .5);
        Check(PreviewAlpha() == 0 && PreviewAlpha(selection, 0) == 0 && halfway > 0 && halfway < peak &&
            PreviewAlpha(deselection, 0) == peak && PreviewAlpha(deselection, 1) == 0,
            "Managed preview alpha at idle, Select and Deselect");
        Reject(() => after.BuildButtonHighlightStep(edited.Sdf, edited.Offset, control.Offset, artwork.Offset, frames, 1),
            "already has");
        Check(original.ReplayProjectJournal(authored.Journal).Bytes.AsSpan().SequenceEqual(authored.Bytes),
            "Independent replay of the authored highlight");
        Check(original.RestoreManagedHistory(prior.Journal).Bytes.AsSpan().SequenceEqual(prior.Bytes) &&
            original.RestoreManagedHistory(authored.Journal).Bytes.AsSpan().SequenceEqual(authored.Bytes),
            "Undo and redo restore the full revisions");

        var selectTrack = WorkspaceAnimation.Read(after, edited).Single(s => s.Scene.Offset == selection.Scene)
            .Tracks.Single(t => t.Track.Object == artwork.Offset && t.Track.Channel == 58);
        var keys = selectTrack.Editable!.Keys;
        Reject(() => WorkspaceAnimation.InsertBeforeStep(edited, selectTrack, keys[0].Offset, null, null, true), "later key");
        Reject(() => WorkspaceAnimation.InsertBeforeStep(edited, selectTrack, keys[1].Offset, frames, null, true), "strictly between");
        string midpoint = WorkspaceAnimation.InsertBeforeStep(edited, selectTrack, keys[1].Offset, null, null, true);
        var insertion = original.AppendManagedJournal(midpoint, authored.Journal);
        var inserted = Package.Parse(insertion.Bytes);
        var pageWithKey = inserted.Pages.Single(p => p.Name == pageName);
        var insertedTrack = WorkspaceAnimation.Read(inserted, pageWithKey).Single(s => s.Scene.Offset == selection.Scene)
            .Tracks.Single(t => t.Track.Object == artwork.Offset && t.Track.Channel == 58);
        Check(insertedTrack.Editable != null && insertedTrack.Track.Keys.Select(k => (k.Frame, k.Value))
            .SequenceEqual(new (double, double)[] { (0, 0), (frames / 2d, .5), (frames, 1) }),
            "Insert before adds the sampled midpoint while preserving both endpoints");
        Reject(() => inserted.BuildExistingButtonHighlightPulseStep(pageWithKey.Sdf, pageWithKey.Offset, artwork.Offset),
            "same value");

        var generatedPulse = original.AppendManagedJournal(
            before.BuildButtonHighlightStep(page.Sdf, page.Offset, button.Offset, highlight.Offset, 50, 1, true), prior.Journal);
        Check(generatedPulse.Transactions == prior.Transactions + 1, "A generated pulse is atomic");
        var pulse = CheckPulse(generatedPulse.Bytes, new[] { 0d, 5, 20, 50 });
        var pulsePage = pulse.Pages.Single(p => p.Name == pageName);
        Reject(() => pulse.BuildExistingButtonHighlightPulseStep(pulsePage.Sdf, pulsePage.Offset, pulsePage.Objects.Single(o => o.Name == sprite.Name).Offset),
            "already pulses");

        var curve = insertedTrack.Editable!;
        var endpoints = new[] { curve.Keys[0], curve.Keys[^1] }.Select(k => new
        {
            sdf = pageWithKey.Sdf, page = pageWithKey.Offset, id = curve.Id, index = k.Index, frame = k.Frame, value = .4f
        });
        var shaped = original.AppendManagedJournal(JsonSerializer.Serialize(new { keyframes = endpoints }), insertion.Journal);
        var shapedPage = Package.Parse(shaped.Bytes);
        var shapedTarget = shapedPage.Pages.Single(p => p.Name == pageName);
        var upgrade = original.AppendManagedJournal(shapedPage.BuildExistingButtonHighlightPulseStep(shapedTarget.Sdf, shapedTarget.Offset, artwork.Offset), shaped.Journal);
        CheckPulse(upgrade.Bytes, new[] { 0d, frames / 2d, frames });
        Check(original.RestoreManagedHistory(shaped.Journal).Bytes.AsSpan().SequenceEqual(shaped.Bytes) &&
            original.ReplayProjectJournal(generatedPulse.Journal).Bytes.AsSpan().SequenceEqual(generatedPulse.Bytes),
            "Pulse undo restores one-shot behavior and independent replay reproduces the pulse");

        Package CheckPulse(byte[] bytes, double[] framesInCurve)
        {
            var package = Package.Parse(bytes);
            var target = package.Pages.Single(p => p.Name == pageName);
            var registered = package.ReadWorkspaceLogic(target.Sdf, target.Offset).Buttons.Single();
            var focus = package.ReadAuthoredTiming(target.Sdf, target.Offset).Selections;
            var focusScene = package.ReadRenderScenes(target.Sdf, target.Offset).Single(s => s.Offset == focus.Single(b => b.Action == 0).Scene);
            var releaseScene = package.ReadRenderScenes(target.Sdf, target.Offset).Single(s => s.Offset == focus.Single(b => b.Action == 1).Scene);
            var opacity = focusScene.Tracks.Single(t => t.Channel == 58);
            double period = focusScene.Last - focusScene.First;
            double sampleFrame = framesInCurve[1];
            Check(opacity.Keys.Select(k => k.Frame).SequenceEqual(framesInCurve) && opacity.Pre == 1 && opacity.Post == 2 &&
                opacity.Keys[0].Value == opacity.Keys[^1].Value &&
                RenderEnvelope.ValueAt(opacity, sampleFrame) == RenderEnvelope.ValueAt(opacity, period * 2 + sampleFrame), "Repeating opacity envelope");
            var release = releaseScene.Tracks.Single(t => t.Channel == 58);
            Check(release.Post == 1 && release.Keys[^1].Value == 0, "Deselect remains a one-shot fade to transparent");
            var stop = registered.Events.Single(e => e.EventId == 1).Expressions.Single(e => e.Atoms.Last().Function == "SceneStop");
            Check(stop.Atoms.Where(a => a.Type == 7).Select(a => a.Text).SequenceEqual(new[] { focusScene.Name, "" }) &&
                package.ReadDirectPageLinks(target.Sdf, target.Offset).Single().Destination == home.Name,
                "Native Deselect stops this exact pulse and navigation is preserved");
            return package;
        }
        Console.WriteLine($"PASS one-shot fades, key insertion, new and retrofitted pulses, native stop, and replay ({generatedPulse.Sha256})");
    }
}
