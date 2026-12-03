namespace DSF.MenusMaster.Core;

public sealed partial class Package
{
    private sealed record PageRemovalPlan(AdGraph Graph, int Menu, int Array, int[] Pages, int Index,
        int SceneContainer, DirectPageLink[] IncomingLinks);

    public DirectPageLink[] InspectPageRemoval(Package original, int sdf, int page, string name) =>
        PlanPageRemoval(original, sdf, page, name).IncomingLinks;

    private PageRemovalPlan PlanPageRemoval(Package original, int sdf, int page, string name)
    {
        Need(original.IsAuthenticatedOriginal, "Page removal requires an authenticated AD original.");
        int ordinal = Blocks.FindIndex(block => block.Sdf == sdf && block.Version == 173);
        var source = Parse(original.data);
        Need(ordinal >= 0 && ordinal < source.Blocks.Count && source.Blocks[ordinal].Version == 173,
            "Page removal requires a matching AD block.");
        int sourceSdf = source.Blocks[ordinal].Sdf;
        Need(page >= source.I(sourceSdf + 16) &&
            !source.Pages.Any(p => p.Sdf == sourceSdf && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)),
            "Only pages added to the authenticated original can be removed.");
        ValidateNewPageName(name);

        var scope = Pages.Where(p => p.Sdf == sdf).ToArray();
        var names = scope.Where(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray();
        Need(names.Length == 1 && names[0].Name == name && names[0].Offset == page, "Missing, stale, or ambiguous page identity.");
        var target = names[0];
        var graph = new AdGraph(this, sdf);
        var (menu, array, pages) = ReadPageRegistration(graph, target);
        int index = Array.IndexOf(pages, page);
        Need(index >= 0 && pages.Length > 1, "The registered page cannot be removed.");

        // A generated page retains the shell's back references. Authored objects
        // also point to their owning page through the common object header.
        var local = new HashSet<int> { array + 4 * index };
        foreach (var span in EmptyPageProfile)
        {
            foreach (var (field, _) in span.References.Where(r => r.Target == "p"))
                local.Add(ResolvePageRole(span.Role) + field);
        }
        foreach (var obj in target.Objects) local.Add(obj.Offset + 0x10);
        Need(Inbound(graph, page, EmptyPageProfile[0].Size).All(r => r.Target == page && local.Contains(r.Slot)),
            "The page has an unsupported inbound pointer.");

        var links = scope.Where(p => p.Offset != page).SelectMany(p => DirectLinks(p, graph))
            .Where(l => string.Equals(l.Destination, name, StringComparison.OrdinalIgnoreCase)).ToArray();
        Need(links.Length <= 64 && links.All(l => l.Writable && HasWritableDestinationSize(graph, l.Button)),
            "An incoming native link has a protected destination.");
        int sceneContainer = RequiredPtr(graph, page + 0xc4);
        var knownNames = links.Select(link => link.Button + 0xc4).Append(page).Append(sceneContainer).ToHashSet();
        Need(graph.Name(RequiredPtr(graph, page)) == name && graph.Name(RequiredPtr(graph, sceneContainer)) == name &&
            HasPackedName(page, name) && HasPackedName(sceneContainer, name), "Unsupported generated page name profile.");
        foreach (var (address, owners) in graph.Incoming)
        {
            if (MatchesPageName(address))
                Need(owners.All(knownNames.Contains), "Another serialized reference uses this page name.");
        }
        return new(graph, menu, array, pages, index, sceneContainer, links);

        int ResolvePageRole(string role)
        {
            int address = page;
            foreach (string field in role.Split('.').Skip(1))
                address = RequiredPtr(graph, address + Convert.ToInt32(field, 16));
            return address;
        }

        bool HasPackedName(int address, string expected) => graph.Word(address + 4) == PagePacked(expected) &&
            HasPrivateScalar(graph, address + 4);

        bool MatchesPageName(int address)
        {
            if (address >= graph.Size - name.Length || data[graph.Start + address + name.Length] != 0) return false;
            for (int i = 0; i < name.Length; i++)
            {
                char candidate = (char)data[graph.Start + address + i];
                if (char.ToUpperInvariant(candidate) != char.ToUpperInvariant(name[i])) return false;
            }
            return true;
        }
    }

    private byte[] CompilePageRemoval(Package original, int sdf, int page, string name)
    {
        Need(CanCompile, "Authenticated original or replay-verified session required");
        var plan = PlanPageRemoval(original, sdf, page, name);
        var rebuild = new PageRebuild(this, plan.Graph, sdf);
        // Compact the page registry in place. Keep unregistered allocations and
        // their metadata intact, so no remaining pointer can be made dangling.
        for (int i = plan.Index; i < plan.Pages.Length - 1; i++)
            rebuild.Pointer(plan.Array + 4 * i, plan.Pages[i + 1]);
        rebuild.ClearPointer(plan.Array + 4 * (plan.Pages.Length - 1));
        rebuild.Scalar(plan.Menu + 0x1b0, (uint)(plan.Pages.Length - 1));

        // Stock CbuttonPage records use a private empty string and its packed
        // one-byte length when no destination is assigned.
        foreach (var link in plan.IncomingLinks) SetEmptyName(link.Button + 0xc4);
        // Give the unregistered shell no active name so a fresh page can reuse
        // the name without colliding with these two internal references.
        SetEmptyName(page);
        SetEmptyName(plan.SceneContainer);

        byte[] bytes = rebuild.Build();
        var check = Parse(bytes);
        var remaining = plan.Pages.Where(address => address != page).ToArray();
        Need(check.Pages.Count == Pages.Count - 1 && check.Pages.Where(p => p.Sdf == sdf).Select(p => p.Offset).SequenceEqual(remaining),
            "Page registry differs from the verified removal plan.");
        ValidateOriginalPageInventory(check, removedPage: page, removedSdf: sdf);
        var graph = new AdGraph(check, sdf);
        var ids = plan.IncomingLinks.Select(l => (l.Page, l.Button)).ToHashSet();
        foreach (var previous in Pages.Where(p => p.Sdf == sdf && p.Offset != page))
        {
            var current = check.Pages.Single(p => p.Sdf == sdf && p.Offset == previous.Offset);
            var before = DirectLinks(previous, plan.Graph);
            var after = check.DirectLinks(current, graph);
            Need(RegisteredButtons(previous, plan.Graph).SequenceEqual(RegisteredButtons(current, graph)) &&
                after.Where(l => !ids.Contains((l.Page, l.Button))).SequenceEqual(before.Where(l => !ids.Contains((l.Page, l.Button)))),
                "Another native control or destination changed.");
            foreach (var link in before.Where(l => ids.Contains((l.Page, l.Button))))
            {
                var cleared = after.Single(l => l.Button == link.Button);
                Need(cleared == link with { Destination = "", Reference = cleared.Reference } &&
                    cleared.Writable && graph.Word(cleared.Reference) == 0 &&
                    graph.Word(link.Button + 0xc8) == PagePacked(""), "Native destination was not safely cleared.");
            }
        }
        return bytes;

        void SetEmptyName(int slot)
        {
            rebuild.Pointer(slot, rebuild.Allocate(new byte[4]));
            rebuild.Scalar(slot + 4, PagePacked(""));
        }
    }

    private static bool HasPrivateScalar(AdGraph graph, int slot) =>
        Enumerable.Range(slot, 4).All(q => !graph.Relocations.Contains(q) && !graph.Classes.ContainsKey(q) && !graph.Incoming.ContainsKey(q));

    private static bool HasWritableDestinationSize(AdGraph graph, int button)
    {
        int slot = button + 0xc8;
        uint packed = graph.Word(slot);
        return (packed & 65535) == 1 && (packed >> 16) is >= 1 and <= 511 && HasPrivateScalar(graph, slot);
    }
}
