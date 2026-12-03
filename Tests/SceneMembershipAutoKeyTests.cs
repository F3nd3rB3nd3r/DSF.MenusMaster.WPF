using System.Text.Json;
using DSF.MenusMaster.Core;

internal static class SceneMembershipAutoKeyTests
{
    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidDataException(message);
    }

    static void Reject(Action action, string reason)
    {
        try { action(); }
        catch (InvalidDataException ex) when (ex.Message.Contains(reason, StringComparison.OrdinalIgnoreCase)) { return; }
        throw new InvalidDataException("Expected rejection: " + reason);
    }

    static TimelineScene Timeline(Package package, Page page, string scene) =>
        WorkspaceAnimation.Read(package, page).Single(s => s.Scene.Name == scene);

    public static void Run(Func<string, string> locate)
    {
        const int sdf = 0x2d0020, pageOffset = 0xc77c8, obj = 0xb40ec;
        const string sceneName = "MembershipAndKeys";
        var source = Package.Open(locate("GUI_Permanent(3).fchunk"));
        Page PageAt(Package package) => package.Pages.Single(p => p.Sdf == sdf && p.Offset == pageOffset);
        MenuObject ObjectAt(Page page) => page.Objects.Single(o => o.Offset == obj && o.Name == "Spr.WhiteSquare");
        var draft = new ManagedPendingEdits(source, null);
        var stockPage = PageAt(source);
        var stock = ObjectAt(stockPage);
        Check(WorkspaceAnimation.SupportsSceneMembership(stockPage, stock) &&
            WorkspaceAnimation.Membership(Timeline(source, stockPage, "Main"), obj).Status == SceneMembershipStatus.Empty,
            "Authenticated Main trackless membership template");
        var created = draft.StageAtomic(WorkspaceAnimation.CreateSceneStep(stockPage, sceneName, 0, 30, true));
        var package = Package.Parse(created.Bytes);
        var page = PageAt(package);
        var scene = Timeline(package, page, sceneName);
        int sc = scene.Scene.Offset;

        Check(WorkspaceAnimation.Membership(scene, obj).Status == SceneMembershipStatus.Absent, "Absent membership");
        string register = WorkspaceAnimation.SceneMembershipStep(page, scene, ObjectAt(page), true, true);
        Reject(() => package.CompileSceneMembershipV1010(sdf, pageOffset, sc, sceneName, obj, stock.Name, true), "Authenticated");
        Reject(() => WorkspaceAnimation.SceneMembershipStep(page, scene, ObjectAt(page), true, false), "supported object");
        var added = draft.StageAtomic(register);
        package = Package.Parse(added.Bytes);
        page = PageAt(package);
        scene = Timeline(package, page, sceneName);
        Check(WorkspaceAnimation.Membership(scene, obj) == new SceneMembershipInfo(SceneMembershipStatus.Empty, 0) &&
            scene.Scene.Members.SequenceEqual(new[] { obj }) && scene.Scene.Tracks.Count == 0, "Empty membership reparses");
        var main = Timeline(package, page, "Main").SerializedMembers!.Single(m => m.Object == obj);
        var member = scene.SerializedMembers!.Single();
        Check(added.Bytes.AsSpan(sdf + 20 + main.Offset, 4).SequenceEqual(added.Bytes.AsSpan(sdf + 20 + member.Offset, 4)),
            "The original same-object opaque member word is preserved");
        int Count(Package candidate) => candidate.SampleSceneSet(sdf, pageOffset, new[] { new SceneRequest(sc, 15) }).Objects[obj].Count;
        Check(Count(Package.Parse(created.Bytes)) == 0 && Count(package) == 1, "Trackless registration changes managed scene activation");
        Reject(() => draft.StageAtomic(register), "already registered");
        Check(draft.Candidate!.Sha256 == added.Sha256, "Rejected duplicate preserves draft");

        var removed = draft.StageAtomic(WorkspaceAnimation.SceneMembershipStep(page, scene, ObjectAt(page), false, true));
        var removedPackage = Package.Parse(removed.Bytes);
        Check(Count(removedPackage) == 0 && WorkspaceAnimation.Membership(Timeline(removedPackage, PageAt(removedPackage), sceneName), obj).Status == SceneMembershipStatus.Absent,
            "Unregistration clears the singleton list and activation");
        Check(source.RestoreManagedHistory(added.Journal).Bytes.AsSpan().SequenceEqual(added.Bytes) &&
            source.ReplayProjectJournal(removed.Journal).Bytes.AsSpan().SequenceEqual(removed.Bytes), "Exact undo target and independently replayed removal");

        // Continue from the registered revision. New tracks must reuse its member.
        var beforeObject = package.ReadAdObjectInspection(sdf, pageOffset, obj);
        var axes = WorkspaceAnimation.AutoKeyFields(page, scene, ObjectAt(page), 15, true);
        float x = axes[0].Value!.Value, y = axes[1].Value!.Value;
        Check(axes[0].CanKey && axes[1].CanKey && WorkspaceAnimation.AutoKeyStep(page, scene, ObjectAt(page), 15, [x, y, null, null], true) == null,
            "Unchanged fields generate no journal edit");
        var keyBoth = WorkspaceAnimation.AutoKeyStep(page, scene, ObjectAt(page), 15, [x + .1f, y + .2f, null, null], true)!;
        var keyed = source.AppendManagedJournal(keyBoth, added.Journal);
        package = Package.Parse(keyed.Bytes);
        page = PageAt(package);
        scene = Timeline(package, page, sceneName);
        Check(keyed.Transactions == added.Transactions + 1 && scene.SerializedMembers!.Single().Offset == member.Offset &&
            WorkspaceAnimation.Membership(scene, obj) == new SceneMembershipInfo(SceneMembershipStatus.Tracked, 2),
            "Two keyed axes share one transaction and reuse the registered member");
        Check(scene.Tracks.Single(t => t.Track.Channel == 0).Track.Keys.Select(k => (k.Frame, (float)k.Value))
            .SequenceEqual(new[] { (0d, x), (15d, x + .1f), (30d, x) }), "New curve anchors unchanged stored values at both endpoints");
        string rawRemoval = JsonSerializer.Serialize(new { sceneMembershipV1010 = new { sdf, page = pageOffset, scene = sc,
            sceneName, @object = obj, objectName = stock.Name, register = false } });
        Reject(() => source.AppendManagedJournal(rawRemoval, keyed.Journal), "no serialized tracks");

        var adjusted = source.AppendManagedJournal(WorkspaceAnimation.AutoKeyStep(page, scene, ObjectAt(page), 15, [x + .3f, null, null, null], true)!, keyed.Journal);
        package = Package.Parse(adjusted.Bytes);
        page = PageAt(package);
        scene = Timeline(package, page, sceneName);
        var inserted = source.AppendManagedJournal(WorkspaceAnimation.AutoKeyStep(page, scene, ObjectAt(page), 20, [x + .4f, null, null, null], true)!, adjusted.Journal);
        package = Package.Parse(inserted.Bytes);
        page = PageAt(package);
        scene = Timeline(package, page, sceneName);
        Check(scene.Tracks.Single(t => t.Track.Channel == 0).Track.Keys.Select(k => (k.Frame, (float)k.Value))
            .SequenceEqual(new[] { (0d, x), (15d, x + .3f), (20d, x + .4f), (30d, x) }), "Existing key value and inserted interior key");
        var afterObject = package.ReadAdObjectInspection(sdf, pageOffset, obj);
        Check(beforeObject.BaseValues.Concat(beforeObject.ResetValues).Select(v => (v.Offset, v.RawHex))
            .SequenceEqual(afterObject.BaseValues.Concat(afterObject.ResetValues).Select(v => (v.Offset, v.RawHex))), "Stored base and reset words are preserved");
        Check(source.ReplayProjectJournal(inserted.Journal).Bytes.AsSpan().SequenceEqual(inserted.Bytes), "Exact multi-axis/update/insert replay");

        var rawOnly = scene with { Tracks = [], SerializedMembers = [new(member.Offset, obj, [0u, 1337u])] };
        Check(WorkspaceAnimation.Membership(rawOnly, obj).TrackCount == 2 &&
            WorkspaceAnimation.AutoKeyFields(page, rawOnly, ObjectAt(page), 15, true)[0].CanKey == false,
            "Serialized-only tracks count as membership and block Auto Key on occupied channels");
        Reject(() => WorkspaceAnimation.AutoKeyStep(page, rawOnly, ObjectAt(page), 15, [x + 1, null, null, null], true), "verified Auto Key");
        Reject(() => WorkspaceAnimation.AutoKeyStep(page, Timeline(package, page, "Main"), ObjectAt(page), 0, [x + 1, null, null, null], true), "secondary scene");
        CheckScale(locate);
        Console.WriteLine("PASS AD membership activation, singleton/middle/tail removal, exact undo/replay and position/scale Auto Key");
    }

    static void CheckScale(Func<string, string> locate)
    {
        const int sdf = 0x131a020, pageOffset = 0x5799a4;
        const string sceneName = "ScaleAutoKey";
        var source = Package.Open(locate("GUI_FrontEnd(10).fchunk"));
        Page PageAt(Package p) => p.Pages.Single(x => x.Sdf == sdf && x.Offset == pageOffset);
        var draft = new ManagedPendingEdits(source, null);
        draft.StageAtomic(WorkspaceAnimation.CreateSceneStep(PageAt(source), sceneName, 0, 30, true));
        Package Working() => Package.Parse(draft.Candidate!.Bytes);
        string[] names = ["Msh.yellowBarUnderline", "logo", "background_fade"];
        void Change(string name, bool register)
        {
            var before = Working();
            var page = PageAt(before);
            var visual = page.Objects.Single(o => o.Name == name);
            draft.StageAtomic(WorkspaceAnimation.SceneMembershipStep(page, Timeline(before, page, sceneName), visual, register, true));
        }
        foreach (string name in names) Change(name, true);
        Change(names[1], false);
        Change(names[2], false);
        var package = Working();
        var page = PageAt(package);
        var scene = Timeline(package, page, sceneName);
        var obj = page.Objects.Single(o => o.Name == names[0]);
        Check(scene.Scene.Members.SequenceEqual(new[] { obj.Offset }), "Middle and tail unlinks preserve the first member");
        var fields = WorkspaceAnimation.AutoKeyFields(page, scene, obj, 0, true);
        var keyed = draft.StageAtomicSequence(WorkspaceAnimation.AutoKeyStep(page, scene, obj, 0, [null, null, .65f, .8f], true)!);
        package = Package.Parse(keyed.Bytes);
        scene = Timeline(package, PageAt(package), sceneName);
        Check(scene.Tracks.Count == 2 && scene.Tracks.OrderBy(t => t.Track.Channel).Select(t => t.Track.Keys[0].Value).SequenceEqual(new[] { (double).65f, (double).8f }) &&
            scene.Tracks.OrderBy(t => t.Track.Channel).Select(t => (float)t.Track.Keys[^1].Value).SequenceEqual(fields.Skip(2).Select(f => f.Value!.Value)),
            "Both scale axes honor the first playhead frame and preserve the opposite endpoints");

        var mainMenu = source.Pages.Single(x => x.Sdf == sdf && x.Name == "Main Menu");
        var extras = mainMenu.Objects.Single(o => o.Name == "Text.MainMenu_Extras");
        var outgoing = Timeline(source, mainMenu, "OUT");
        float frame = (float)((outgoing.Scene.First + outgoing.Scene.Last) / 2);
        var constant = outgoing.Tracks.Single(t => t.Track.Object == extras.Offset && t.Track.Channel == 1).Track.Constant!.Value;
        var conversion = source.AppendManagedJournal(WorkspaceAnimation.AutoKeyStep(mainMenu, outgoing, extras, frame,
            [null, (float)constant + .03f, null, null], true)!);
        var changed = Package.Parse(conversion.Bytes);
        var after = Timeline(changed, changed.Pages.Single(x => x.Sdf == sdf && x.Offset == mainMenu.Offset), "OUT");
        var track = after.Tracks.Single(t => t.Track.Object == extras.Offset && t.Track.Channel == 1).Track;
        Check(track.Keys.Count == 3 && track.Keys[0].Value == constant && track.Keys[^1].Value == constant &&
            track.Keys[1].Frame == frame && track.Keys[1].Value == (float)constant + .03f,
            "Private constant conversion preserves the original value at both endpoints");
    }
}
