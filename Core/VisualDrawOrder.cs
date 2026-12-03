namespace DSF.MenusMaster.Core;

public sealed record VisualDrawOrderInfo(int Index, int[] Objects);

public sealed partial class Package
{
    private sealed record VisualDrawOrderPlan(AdGraph Graph, RenderSchedule Schedule, int[] Nodes, VisualDrawOrderInfo Info);

    private static bool IsDrawable2DLeaf(MenuObject o, IReadOnlySet<int> parents) =>
        (o.Class is "CObjectSprite" or "CObjectText") && !parents.Contains(o.Offset);

    private VisualDrawOrderPlan PlanVisualDrawOrder(int sdf, int page, int obj, string name)
    {
        var target = Pages.Single(p => p.Sdf == sdf && p.Offset == page && p.Version == 173);
        var graph = new AdGraph(this, sdf);
        var byId = target.Objects.ToDictionary(o => o.Offset);
        var parents = target.Objects.Where(o => o.Parent.HasValue).Select(o => o.Parent!.Value).ToHashSet();
        Need(byId.TryGetValue(obj, out var selected) && selected.Name == name && IsDrawable2DLeaf(selected, parents),
            "Select an individual sprite or text object.");
        Need(target.Objects.Count <= 4096 && target.Objects.All(o => Is2D(o) && o.MaskBits == 0),
            "Draw order editing requires an unmasked 2D page.");
        var schedule = ReadRenderSchedule(target, graph);
        Need(schedule.Supported && schedule.Unmatched.Count == 0 && schedule.Zones.Count == 0 &&
            schedule.Events.All(e => e.Kind == "draw" && e.Drawing == 0 && e.Applied == 0) &&
            schedule.Events.Select(e => e.Offset).Order().SequenceEqual(byId.Keys.Order()),
            "This page has no verified linear draw schedule.");

        int container = RequiredPtr(graph, page + 0xac);
        var groups = GraphChain(graph, graph.Ptr(container + 4), 12, 16);
        var drawGroups = groups.Where(g => graph.Name(RequiredPtr(graph, g)) == "D").ToArray();
        Need(drawGroups.Length == 1, "A unique draw group is required.");
        int group = drawGroups[0];
        int groupIndex = groups.IndexOf(group);
        AnimationOwners(graph, group, 16, new[] { groupIndex == 0 ? container + 4 : groups[groupIndex - 1] + 12 });
        AnimationShape(graph, group, 16, null, graph.Ptr(group + 12).HasValue ? new[] { 0, 8, 12 } : new[] { 0, 8 });
        var subgroups = GraphChain(graph, graph.Ptr(group + 8), 24, 28);
        for (int i = 0; i < subgroups.Count; i++)
        {
            int subgroup = subgroups[i];
            var nodes = GraphChain(graph, graph.Ptr(subgroup + 4), 4, 16);
            int selectedIndex = nodes.FindIndex(node => graph.Ptr(node + 8) == obj);
            if (selectedIndex < 0) continue;

            AnimationOwners(graph, subgroup, 28, new[] { i == 0 ? group + 8 : subgroups[i - 1] + 24 });
            AnimationShape(graph, subgroup, 28, null, graph.Ptr(subgroup + 24).HasValue
                ? new[] { 4, 12, 16, 24 } : new[] { 4, 12, 16 });
            Need(graph.Word(subgroup + 20) == 1, "Unsupported draw subgroup layout.");
            nodes = ReadValidatedRenderSubgroup(graph, subgroup);
            var ids = nodes.Select(node => RequiredPtr(graph, node + 8)).ToArray();
            bool Peer(int at) => byId[ids[at]].Parent == selected.Parent && IsDrawable2DLeaf(byId[ids[at]], parents) &&
                graph.Word(nodes[at] + 12) == graph.Word(nodes[selectedIndex] + 12);
            // Stop before a group, mesh, different parent, or different list-node profile.
            int first = selectedIndex, last = selectedIndex;
            while (first > 0 && Peer(first - 1)) first--;
            while (last + 1 < nodes.Count && Peer(last + 1)) last++;
            Need(last > first, "No adjacent sprite or text peers share this draw subgroup and parent.");
            var editableNodes = nodes.GetRange(first, last - first + 1).ToArray();
            Need(editableNodes.All(node => graph.PrivateWord(node + 8)), "Protected draw order reference.");
            return new(graph, schedule, editableNodes, new(selectedIndex - first, ids[first..(last + 1)]));
        }
        throw new InvalidDataException("The selected object is missing from the draw group.");
    }

    public VisualDrawOrderInfo InspectVisualDrawOrder(int sdf, int page, int obj, string name) =>
        PlanVisualDrawOrder(sdf, page, obj, name).Info;

    private byte[] CompileVisualDrawOrder(int sdf, int page, int obj, string name, int index)
    {
        Need(CanCompile, "Authenticated original or replay-verified session required.");
        var plan = PlanVisualDrawOrder(sdf, page, obj, name);
        var graph = plan.Graph;
        var info = plan.Info;
        Need(index >= 0 && index < info.Objects.Length && index != info.Index, "Choose a different draw position within the listed peers.");
        var ordered = info.Objects.ToList();
        ordered.RemoveAt(info.Index);
        ordered.Insert(index, obj);
        byte[] output = (byte[])data.Clone();
        for (int i = 0; i < ordered.Count; i++)
            if (ordered[i] != info.Objects[i]) PutWord(output, graph.Start + plan.Nodes[i] + 8, (uint)ordered[i]);

        var check = Parse(output);
        var verified = check.PlanVisualDrawOrder(sdf, page, obj, name);
        var expected = info.Objects.Zip(ordered).ToDictionary(pair => pair.First, pair => pair.Second);
        var expectedSchedule = plan.Schedule.Events.Select(e => expected.TryGetValue(e.Offset, out var mapped) ? e with { Offset = mapped } : e);
        Need(verified.Info.Index == index && verified.Info.Objects.SequenceEqual(ordered) && verified.Nodes.SequenceEqual(plan.Nodes) &&
            verified.Schedule.Events.SequenceEqual(expectedSchedule) && check.Directory.SequenceEqual(Directory) && check.Blocks.SequenceEqual(Blocks) &&
            verified.Graph.Relocations.SetEquals(graph.Relocations), "Draw order failed fixed-footprint reparse.");
        return output;
    }
}
