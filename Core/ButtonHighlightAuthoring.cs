using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed partial class Package
{
    const int HighlightTintOffset = 0x54;
    const int HighlightTintModeOffset = 0x58;
    const int SpriteAlphaChannel = 58;

    static void CheckHighlightSprite(Page page, AdGraph g, MenuObject sprite, IReadOnlySet<int> controlVisuals)
    {
        int at = sprite.Offset;
        Need(sprite.Class == "CObjectSprite" && sprite.Parent == null &&
            page.Objects.All(o => o.Parent != at) && sprite.MaskBits == 0 &&
            sprite.TextureUid != null && sprite.NativeSize is { Length: 2 } &&
            sprite.NativeSize.All(v => float.IsFinite(v) && v > 0),
            "Choose a standalone textured root sprite with no children or masking.");
        Need(!controlVisuals.Contains(at), "The highlight must be separate from registered control visuals.");
        Need(g.Word(at + 0x60) == 0 && g.Word(at + HighlightTintModeOffset) is 0 or 3 && g.Word(at + 0x6C) == 2,
            "This sprite's color or framebuffer mode cannot use the bounded alpha highlight.");
        Need(Enumerable.Range(at + HighlightTintOffset, 8).All(slot =>
                !g.Relocations.Contains(slot) && !g.Classes.ContainsKey(slot) && !g.Incoming.ContainsKey(slot)),
            "Protected sprite tint storage.");
        // Inspect serialized members and channels, including tracks the preview decoder might omit.
        var memberships = (from scene in PageScenes(g, page)
            from member in GraphChain(g, g.Ptr(scene + 64), 12, 16)
            where g.Ptr(member + 4) == at
            select (Scene: scene, Member: member)).ToArray();
        Need(memberships.Length == 1 && g.Name(RequiredPtr(g, memberships[0].Scene)) == "Main" &&
            GraphChain(g, g.Ptr(memberships[0].Member + 8), 20, 24).All(track => g.Word(track + 12) is 0 or 1 or 34 or 35),
            "Choose a sprite with a single Main membership and only position or scale tracks.");
    }

    static HashSet<int> HighlightControlVisuals(Page page, AdGraph g) =>
        RegisteredButtons(page, g).SelectMany(b => new[] { g.Ptr(b.Button + 12), g.Ptr(b.Button + 0x78) })
            .OfType<int>().ToHashSet();

    public MenuObject[] ReadButtonHighlightSprites(int sdf, int page)
    {
        var target = Pages.Single(p => p.Sdf == sdf && p.Offset == page && p.Version == 173);
        var g = new AdGraph(this, sdf);
        var bound = HighlightControlVisuals(target, g);
        var result = new List<MenuObject>();
        foreach (var sprite in target.Objects.Where(o => o.Class == "CObjectSprite"))
        {
            try
            {
                CheckHighlightSprite(target, g, sprite, bound);
                if (target.Objects.Count(o => string.Equals(o.Name, sprite.Name, StringComparison.OrdinalIgnoreCase)) == 1)
                    result.Add(sprite);
            }
            catch (InvalidDataException) { }
        }
        return result.OrderBy(o => o.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public string BuildButtonHighlightStep(int sdf, int page, int button, int sprite, int frames, float opacity) =>
        BuildButtonHighlightStep(sdf, page, button, sprite, frames, opacity, false);

    public string BuildButtonHighlightStep(int sdf, int page, int button, int sprite, int frames, float opacity, bool pulse)
    {
        Need(frames is >= 1 and <= 120 && float.IsFinite(opacity) && opacity is >= 0.01f and <= 1,
            "Use 1–120 frames and a peak opacity from 0.01 to 1.");
        int block = Blocks.FindIndex(b => b.Sdf == sdf && b.Version == 173);
        Need(block >= 0, "Button highlights require AD.");
        var target = Pages.Single(p => p.Sdf == sdf && p.Offset == page && p.Version == 173);
        Need(HasUniquePageName(target), "The page needs a unique name in this SDF.");
        var g = new AdGraph(this, sdf);
        var controls = RegisteredButtons(target, g);
        Need(controls.Any(b => b.Button == button) && StandardControl(GraphKind(g, button)), "Choose a supported registered button.");
        string buttonName = g.Name(RequiredPtr(g, button + 4));
        Need(controls.Count(b => string.Equals(g.Name(RequiredPtr(g, b.Button + 4)),
            buttonName, StringComparison.OrdinalIgnoreCase)) == 1, "The button needs a unique name on this page.");
        var events = GraphChain(g, g.Ptr(button + 16), 16, 24);
        Need(!events.Any(e => g.Word(e + 4) == 3 && g.Word(e + 8) is 0 or 1),
            "This button already has a Select or Deselect animation.");
        Need(new uint[] { 0, 1 }.All(action => events.Count(e =>
            GraphKind(g, e) == "CbuttonParamCommand" && g.Word(e + 4) == 9 && g.Word(e + 8) == action &&
            g.Ptr(e + 12) == button) == 1), "This button needs native Select and Deselect event anchors.");

        var visual = target.Objects.SingleOrDefault(o => o.Offset == sprite);
        Need(visual != null && target.Objects.Count(o => string.Equals(o.Name, visual.Name, StringComparison.OrdinalIgnoreCase)) == 1,
            "Choose a uniquely named highlight sprite on this page.");
        var scenes = ReadRenderScenes(target, g);
        CheckHighlightSprite(target, g, visual!, HighlightControlVisuals(target, g));
        Need(FindGeneralFloatDonor(g, sdf, -1, sprite, "CObjectSprite", SpriteAlphaChannel) != null,
            "This SDF has no compatible sprite-alpha animation template.");
        if (pulse) Need(FindPulseReference(g, sdf) != null, "This package has no verified stock pulse template.");

        string pageName = target.Name;
        string prefix = $"Highlight_{sprite:X}";
        string select = prefix + "_Select", deselect = prefix + "_Deselect";
        var usedNames = ReadTimingWrappers(target, g).Select(w => w.Name).Concat(scenes.Select(s => s.Name))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (int suffix = 2; usedNames.Contains(select) || usedNames.Contains(deselect); suffix++)
        {
            select = $"{prefix}_{suffix}_Select";
            deselect = $"{prefix}_{suffix}_Deselect";
        }

        var sequence = new List<object>();
        if (g.Word(sprite + HighlightTintModeOffset) != 3 || g.Word(sprite + HighlightTintOffset) >> 24 != 0)
            sequence.Add(new { named = new { block, page = pageName, op = "spriteHighlightIdleV950", @object = visual!.Name } });
        void Animate(string sceneName, int action, int duration, params AuthoredFloatKey[] keys)
        {
            sequence.Add(new { named = new { block, page = pageName, op = "createSceneV480", name = sceneName, first = 0, last = duration } });
            sequence.Add(new { named = new { block, page = pageName, op = "authorFloatChannelV481", sceneName,
                @object = visual!.Name, channel = SpriteAlphaChannel, convertConstant = false,
                keys = keys.Select(k => new { frame = k.Frame, value = k.Value }).ToArray() } });
            sequence.Add(new { named = new { block, page = pageName, op = "bindButtonAnimationV482", button = buttonName, action, sceneName } });
        }
        if (pulse)
        {
            float low = opacity * .4f;
            int release = Math.Min(frames, 30);
            Animate(select, 0, frames, new(0, low), new(frames * .1f, opacity * .9f),
                new(frames * .4f, opacity), new(frames, low));
            Animate(deselect, 1, release, new(0, opacity * .6f), new(release, 0));
            sequence.Add(ButtonHighlightPulseRow(block, target, buttonName, visual!));
        }
        else
        {
            Animate(select, 0, frames, new(0, 0), new(frames, opacity));
            Animate(deselect, 1, frames, new(0, opacity), new(frames, 0));
        }
        return JsonSerializer.Serialize(new { sequence });
    }

    private byte[] CompileSpriteHighlightIdle(int sdf, int page, int obj, string name)
    {
        Need(CanCompile, "Authenticated original or replay-verified session required");
        var target = Pages.Single(p => p.Sdf == sdf && p.Offset == page && p.Version == 173);
        var sprite = target.Objects.Single(o => o.Offset == obj && o.Name == name);
        var g = new AdGraph(this, sdf);
        CheckHighlightSprite(target, g, sprite, HighlightControlVisuals(target, g));
        // Mode 0 used resource colors alone. White RGB preserves those colors
        // when switching that profile to multiplication so channel 58 can fade it.
        uint tint = g.Word(obj + HighlightTintModeOffset) == 0 ? 0x00ffffffu : g.Word(obj + HighlightTintOffset) & 0x00ffffffu;
        var output = (byte[])data.Clone();
        PutWord(output, g.Start + obj + HighlightTintOffset, tint);
        PutWord(output, g.Start + obj + HighlightTintModeOffset, 3);
        var check = Parse(output);
        var graph = new AdGraph(check, sdf);
        Need(graph.Word(obj + HighlightTintOffset) == tint && graph.Word(obj + HighlightTintModeOffset) == 3 &&
            graph.Relocations.SetEquals(g.Relocations) && check.Directory.SequenceEqual(Directory),
            "Highlight tint failed fixed-footprint reparse.");
        return output;
    }
}
