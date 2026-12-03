using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed partial class Package
{
    // The retail FrontEnd Story Mode control couples these two modes with a
    // literal SceneStop on Deselect. Treat that combination as one operation.
    private const int SceneNodeEndMode = 0x14;
    private const int EnvelopePostBehavior = 0x14;
    private const uint SceneContinueMode = 1;
    private const uint EnvelopeRepeat = 2;

    private sealed record PulseReference(int Page, string Expression);
    private sealed record HighlightPulsePlan(string SceneName, int Node, int Envelope, PulseReference Reference);

    private PulseReference? FindPulseReference(AdGraph g, int sdf)
    {
        var page = Pages.SingleOrDefault(p => p.Sdf == sdf && p.Version == 173 && p.Name == "Main Menu");
        if (page == null) return null;
        var timing = ReadAuthoredTiming(page, g);
        var select = timing.Selections.SingleOrDefault(s => s.ButtonName == "button1" && s.Action == 0);
        var deselect = timing.Selections.SingleOrDefault(s => s.ButtonName == "button1" && s.Action == 1);
        if (select == null || deselect == null || select.Button != deselect.Button || select.End != 1 || deselect.End != 0)
            return null;
        if (g.Word(RequiredPtr(g, select.Wrapper + 16) + SceneNodeEndMode) != SceneContinueMode ||
            g.Word(RequiredPtr(g, deselect.Wrapper + 16) + SceneNodeEndMode) != 0)
            return null;
        var scene = ReadRenderScenes(page, g).Single(s => s.Offset == select.Scene);
        if (!scene.Tracks.Any(t => t.Channel == SpriteAlphaChannel && t.Pre == 1 && t.Post == EnvelopeRepeat))
            return null;
        int command = DeselectCommand(g, deselect.Button);
        var donor = ReadLogic(page, g).SingleOrDefault(r => r.Scope == $"event:{command}" &&
            IsTypedEventTemplate(r) && LiteralCall(r, g) is { Name: "SceneStop", Arguments.Length: 3 } call &&
            call.Arguments[1].Text == scene.Name && call.Arguments[2].Text == "");
        return donor == null ? null : new(page.Offset, donor.Id);
    }

    public bool CanAuthorButtonHighlightPulse(int sdf)
    {
        if (!Blocks.Any(b => b.Sdf == sdf && b.Version == 173)) return false;
        try { return FindPulseReference(RenderGraph(sdf), sdf) != null; }
        catch (InvalidDataException) { return false; }
    }

    private static int DeselectCommand(AdGraph g, int button)
    {
        var matches = GraphChain(g, g.Ptr(button + 16), 16, 24).Where(e =>
            GraphKind(g, e) == "CbuttonParamCommand" && g.Word(e + 4) == 9 && g.Word(e + 8) == 1 &&
            g.Ptr(e + 12) == button).ToArray();
        Need(matches.Length == 1, "A unique native Deselect command is required.");
        return matches[0];
    }

    private static object ButtonHighlightPulseRow(int block, Page page, string button, MenuObject sprite) =>
        new { named = new { block, page = page.Name, op = "buttonHighlightPulseV951", button, @object = sprite.Name } };

    public string BuildExistingButtonHighlightPulseStep(int sdf, int page, int sprite)
    {
        var target = Pages.Single(p => p.Sdf == sdf && p.Offset == page && p.Version == 173);
        var visual = target.Objects.Single(o => o.Offset == sprite);
        var g = new AdGraph(this, sdf);
        var scenes = ReadRenderScenes(target, g).Where(s => s.Tracks.Any(t => t.Object == sprite && t.Channel == SpriteAlphaChannel))
            .Select(s => s.Offset).ToHashSet();
        var bindings = ReadAuthoredTiming(target, g).Selections.Where(b => b.Action == 0 && scenes.Contains(b.Scene)).ToArray();
        Need(bindings.Length == 1, "Select the sprite of an existing highlight with one native Select binding.");
        var binding = bindings[0];
        _ = PlanHighlightPulse(target, g, binding.Button, binding.ButtonName, visual);
        int block = Blocks.FindIndex(b => b.Sdf == sdf && b.Version == 173);
        return JsonSerializer.Serialize(new { sequence = new[] { ButtonHighlightPulseRow(block, target, binding.ButtonName, visual) } });
    }

    private HighlightPulsePlan PlanHighlightPulse(Page page, AdGraph g, int button, string name, MenuObject sprite)
    {
        Need(sprite.Class == "CObjectSprite" && sprite.Parent == null && sprite.MaskBits == 0 && sprite.TextureUid != null &&
            page.Objects.All(o => o.Parent != sprite.Offset) && !HighlightControlVisuals(page, g).Contains(sprite.Offset) &&
            g.Word(sprite.Offset + HighlightTintModeOffset) == 3 && g.Word(sprite.Offset + HighlightTintOffset) >> 24 == 0,
            "Select a separate highlight sprite with transparent idle tint.");
        Need(StandardControl(GraphKind(g, button)) && RegisteredButtons(page, g).Any(b => b.Button == button) &&
            g.Name(RequiredPtr(g, button + 4)) == name, "Choose an exactly named registered control.");
        var bindings = ReadAuthoredTiming(page, g).Selections;
        var select = bindings.SingleOrDefault(b => b.Button == button && b.Action == 0);
        var deselect = bindings.SingleOrDefault(b => b.Button == button && b.Action == 1);
        Need(select != null && deselect != null && select.End == 1 && deselect.End == 0 && select.Scene != deselect.Scene &&
            bindings.Count(b => b.Scene == select.Scene) == 1 && bindings.Count(b => b.Scene == deselect.Scene) == 1,
            "Pulse requires dedicated Select and Deselect bindings.");

        var registration = PlanSceneCreation(page, g);
        var scenes = ReadRenderScenes(page, g);
        var wrappers = ReadTimingWrappers(page, g);
        (RenderScene Scene, RenderTrack Track, int Node, int Envelope) ReadFade(AuthoredSelection binding)
        {
            var scene = scenes.Single(s => s.Offset == binding.Scene);
            var wrapper = wrappers.Single(w => w.Offset == binding.Wrapper);
            int wrapperIndex = Array.IndexOf(registration.Wrappers, wrapper.Offset);
            int sceneIndex = Array.IndexOf(registration.Scenes, scene.Offset);
            Need(wrapperIndex >= 0 && sceneIndex > 0 && scene.Name != "Main" && wrapper.Name == scene.Name &&
                wrappers.Count(w => w.Nodes.Any(n => n.Scene == scene.Offset)) == 1,
                "A dedicated non-Main playback wrapper is required.");
            int node = wrapper.Nodes.Single().Offset;
            AnimationShape(g, wrapper.Offset, 28, null, new[] { 0, 8, 16 });
            AnimationOwners(g, wrapper.Offset, 28, new[] { registration.Array + 4 * wrapperIndex });
            AnimationShape(g, node, 36, null, new[] { 24, 28 });
            AnimationOwners(g, node, 36, new[] { wrapper.Offset + 16 });
            AnimationOwners(g, scene.Offset, 304, new[] { registration.Scenes[sceneIndex - 1] + 40, node + 24 });
            var group = PlanGroupScene(g, scene.Offset, sprite.Offset);
            var track = scene.Tracks.SingleOrDefault(t => t.Object == sprite.Offset && t.Channel == SpriteAlphaChannel);
            Need(group.List.Nodes.Count == 1 && group.Tracks.Length == 1 && group.Tracks[0].Holder is int &&
                track != null && track.Pre == 1 && track.Keys.Count >= 2 &&
                track.Keys[0].Frame == scene.First && track.Keys[^1].Frame == scene.Last &&
                track.Keys.All(k => k.Shape == 2 && k.Value is >= 0 and <= 1),
                "Both scenes must contain only this sprite's bounded linear opacity track.");
            int holder = group.Tracks[0].Holder!.Value;
            Need(g.Incoming[holder].Count == 2, "Shared opacity envelope is protected.");
            return (scene, track, node, RequiredPtr(g, holder + 12));
        }

        var focus = ReadFade(select);
        var release = ReadFade(deselect);
        Need(g.Word(focus.Node + SceneNodeEndMode) != SceneContinueMode || focus.Track.Post != EnvelopeRepeat,
            "This highlight already pulses.");
        Need(g.Word(focus.Node + SceneNodeEndMode) == 0 && focus.Track.Post == 1 &&
            g.Word(release.Node + SceneNodeEndMode) == 0 && release.Track.Post == 1 && release.Track.Keys[^1].Value == 0,
            "Unsupported focus or release playback mode.");
        var keys = focus.Track.Keys;
        Need(keys[0].Value == keys[^1].Value && keys.Any(k => k.Value > keys[0].Value),
            "Set the first and last Select opacity to the same value and add a brighter interior key.");

        int command = DeselectCommand(g, button);
        Need(!ReadLogic(page, g).Any(r => r.Scope == $"event:{command}" && LiteralCall(r, g) is { Name: "SceneStop" } call &&
            call.Arguments.Length >= 2 && call.Arguments[1].Text == focus.Scene.Name),
            "This Deselect command already stops the Select scene.");
        var donor = FindPulseReference(g, page.Sdf);
        Need(donor != null, "This package has no verified stock pulse template.");
        return new(focus.Scene.Name, focus.Node, focus.Envelope, donor);
    }

    private byte[] CompileButtonHighlightPulse(int sdf, int page, int button, string buttonName, int sprite, string spriteName)
    {
        Need(CanCompile, "Authenticated original or replay-verified session required.");
        var target = Pages.Single(p => p.Sdf == sdf && p.Offset == page && p.Version == 173);
        var g = new AdGraph(this, sdf);
        var plan = PlanHighlightPulse(target, g, button, buttonName,
            target.Objects.Single(o => o.Offset == sprite && o.Name == spriteName));
        var args = JsonSerializer.SerializeToElement(new object[] { 1, plan.SceneName, "" }).EnumerateArray().ToArray();
        var output = CompileTypedButtonEvent(sdf, page, button, 1, plan.Reference.Page, plan.Reference.Expression, args);

        // The typed command compiler appends in the same SDF and keeps existing payload offsets.
        PutWord(output, g.Start + plan.Node + SceneNodeEndMode, SceneContinueMode);
        PutWord(output, g.Start + plan.Envelope + EnvelopePostBehavior, EnvelopeRepeat);
        var check = Parse(output);
        var graph = new AdGraph(check, sdf);
        var edited = check.Pages.Single(p => p.Sdf == sdf && p.Offset == page);
        var selection = check.ReadAuthoredTiming(edited, graph).Selections.Single(b => b.Button == button && b.Action == 0);
        var scene = check.ReadRenderScenes(edited, graph).Single(s => s.Offset == selection.Scene);
        int command = DeselectCommand(graph, button);
        Need(graph.Ptr(selection.Wrapper + 16) == plan.Node && graph.Word(plan.Node + SceneNodeEndMode) == SceneContinueMode &&
            scene.Name == plan.SceneName && scene.Tracks.Single(t => t.Object == sprite && t.Channel == SpriteAlphaChannel).Post == EnvelopeRepeat &&
            check.ReadLogic(edited, graph).Count(r => r.Scope == $"event:{command}" && LiteralCall(r, graph) is { Name: "SceneStop", Arguments.Length: 3 } call &&
                call.Arguments[0].Raw == 1 && call.Arguments[1].Text == plan.SceneName && call.Arguments[2].Text == "") == 1,
            "Pulse timing and native Deselect stop failed reparse.");
        return output;
    }
}
