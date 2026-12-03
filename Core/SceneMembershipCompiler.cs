namespace DSF.MenusMaster.Core;

public sealed record AdSceneMember(int Offset, int Object, IReadOnlyList<uint> Channels);

public sealed partial class Package
{
    internal IReadOnlyDictionary<int, IReadOnlyList<AdSceneMember>> ReadAdSceneMembers(Page page)
    {
        var g = RenderGraph(page.Sdf);
        var result = new Dictionary<int, IReadOnlyList<AdSceneMember>>();
        foreach (int scene in PageScenes(g, page))
        {
            var members = GraphChain(g, g.Ptr(scene + 0x40), 12, 16);
            if (!HasRecognizedLink(scene + 0x40)) continue;
            var rows = new List<AdSceneMember>(members.Count);
            foreach (int member in members)
            {
                if (!HasRecognizedLink(member + 8) || !HasRecognizedLink(member + 12)) break;
                var tracks = GraphChain(g, g.Ptr(member + 8), 20, 24);
                if (!tracks.All(t => HasRecognizedLink(t + 20))) break;
                rows.Add(new(member, RequiredPtr(g, member + 4), Array.AsReadOnly(tracks.Select(t => g.Word(t + 12)).ToArray())));
            }
            if (rows.Count == members.Count) result.Add(scene, rows.AsReadOnly());
        }
        return result;

        bool HasRecognizedLink(int slot) => g.Relocations.Contains(slot) || g.Word(slot) == 0;
    }

    static void CheckSceneMemberShape(AdGraph g, int member, int owner)
    {
        int[] fields = [4, .. new[] { 8, 12 }.Where(f => g.Ptr(member + f).HasValue)];
        AnimationShape(g, member, 16, null, fields);
        AnimationOwners(g, member, 16, new[] { owner });
        AnimationTerminal(g, member + 8);
        AnimationTerminal(g, member + 12);
    }

    public byte[] CompileSceneMembershipV1010(int sdf, int page, int scene, string sceneName,
        int obj, string objectName, bool register)
    {
        Need(CanCompile, "Authenticated original or replay-verified session required");
        var p = Pages.Single(x => x.Sdf == sdf && x.Offset == page && x.Version == 173);
        var o = p.Objects.Single(x => x.Offset == obj && x.Name == objectName);
        var g = new AdGraph(this, sdf);
        var target = PlanSceneCreation(p, g);
        var sceneMatches = target.Scenes.Where(s => string.Equals(g.Name(RequiredPtr(g, s)), sceneName, StringComparison.OrdinalIgnoreCase)).ToArray();
        Need(sceneMatches.Length == 1 && sceneMatches[0] == scene && g.Name(RequiredPtr(g, scene)) == sceneName &&
            !sceneName.Equals("Main", StringComparison.OrdinalIgnoreCase) &&
            g.Word(scene + 8) == 0 && g.Word(scene + 0x24) == 0, "Unique ungated secondary scene required");
        Need(WorkspaceAnimation.SupportsSceneMembership(p, o) && g.Classes.GetValueOrDefault(obj) == o.Class &&
            g.Ptr(obj + 0x10) == page && g.Ptr(obj + 0x0c) == g.Ptr(g.RootReferenceSlot), "Unsupported scene member object");
        var draw = ReadRenderSchedule(p, g).Events.Where(e => e.Offset == obj).Take(2).ToArray();
        Need(draw.Length == 1 && draw[0] is { Kind: "draw", Drawing: 0, Applied: 0, Zone: null }, "An ordinary unmasked draw is required for scene membership authoring");

        int head = scene + 0x40, count = scene + 0x3c;
        int[] members = ReadMembers(g);
        int[] objects = members.Select(m => RequiredPtr(g, m + 4)).ToArray();
        Need(objects.Distinct().Count() == objects.Length && objects.ToHashSet().IsSubsetOf(p.Objects.Select(v => v.Offset)), "Invalid scene member identities");
        int at = Array.IndexOf(objects, obj);
        Need(register ? at < 0 : at >= 0, register ? "Object already registered in scene" : "Object is absent from scene");
        int link = register ? (members.Length == 0 ? head : members[^1] + 12) : (at == 0 ? head : members[at - 1] + 12);
        Need(!g.Classes.ContainsKey(link) && !g.Incoming.ContainsKey(link) &&
            !g.Relocations.Contains(count) && !g.Classes.ContainsKey(count) && !g.Incoming.ContainsKey(count), "Protected scene list fields");

        int[] expected;
        var rebuild = new PageRebuild(this, g, sdf);
        if (register)
        {
            // Same object, same page and menu. Its Main membership supplies the
            // original untyped record shape, with fresh track/tail links.
            var mains = target.Scenes.Where(s => g.Name(RequiredPtr(g, s)) == "Main").ToArray();
            Need(mains.Length == 1, "A unique Main scene is required for the membership template");
            int main = mains[0];
            var mainMembers = GraphChain(g, g.Ptr(main + 0x40), 12, 16);
            var templates = mainMembers.Where(m => g.Ptr(m + 4) == obj).ToArray();
            Need(templates.Length == 1, "Object needs one authenticated Main scene membership");
            int template = templates[0];
            int index = mainMembers.IndexOf(template);
            CheckSceneMemberShape(g, template, index == 0 ? main + 0x40 : mainMembers[index - 1] + 12);
            int added = rebuild.Allocate(rebuild.Raw(template, 16));
            rebuild.Pointer(added + 4, obj);
            rebuild.Scalar(added + 8, 0);
            rebuild.Scalar(added + 12, 0);
            rebuild.Pointer(link, added);
            expected = members.Append(added).ToArray();
        }
        else
        {
            int retired = members[at];
            Need(g.Ptr(retired + 8) == null && g.Word(retired + 8) == 0, "Only memberships with no serialized tracks can be removed");
            if (at + 1 < members.Length) rebuild.Pointer(link, members[at + 1]);
            else rebuild.ClearPointer(link);
            rebuild.Retire(retired, 16);
            rebuild.CheckRetired(new[] { new SpriteAlloc(retired, 16, false) });
            expected = members.Where(m => m != retired).ToArray();
        }

        rebuild.Scalar(count, (uint)expected.Length << 16);
        var output = rebuild.Build();
        var check = Parse(output);
        var cg = new AdGraph(check, sdf);
        Need(ReadMembers(cg).SequenceEqual(expected) &&
            expected.Select(m => RequiredPtr(cg, m + 4)).SequenceEqual(register ? objects.Append(obj) : objects.Where(v => v != obj)) &&
            (!register || cg.Word(expected[^1] + 8) == 0 && cg.Ptr(expected[^1] + 8) == null) &&
            check.Pages.Count == Pages.Count && check.Blocks.Count == Blocks.Count, "Scene membership reparse mismatch");
        return output;

        int[] ReadMembers(AdGraph graph)
        {
            var nodes = GraphChain(graph, graph.Ptr(head), 12, 16).ToArray();
            Need(nodes.Length < 65535 && graph.Word(count) == (uint)nodes.Length << 16, "Unsupported scene membership count");
            AnimationTerminal(graph, head);
            for (int i = 0; i < nodes.Length; i++)
                CheckSceneMemberShape(graph, nodes[i], i == 0 ? head : nodes[i - 1] + 12);
            return nodes;
        }
    }
}
