using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Text;

namespace DSF.MenusMaster.Core;

public enum AdChannelDescriptorKind { Standard, Extended, Group, Sentinel }

public sealed record AdChannelDescriptor(
    uint Id, string Name, AdChannelDescriptorKind Kind, uint TypeWord, uint Flags, uint Category,
    float RangeHintA, float RangeHintB, int Offset, int FileOffset, string RawHex,
    AdBinaryReference? Lookup, AdBinaryReference NameReference,
    AdBinaryReference? RawGroupLink, AdBinaryReference? GroupChildLink)
{
    public int EmbeddedNode => Offset + 8;
    public string Label => $"{Name} · {Id}";
    public string TypeLabel => TypeWord switch { 5 => "Int32", 6 => "Float32", 7 => "String", _ => $"Type {TypeWord}" };
}

public sealed class AdChannelCatalog
{
    readonly FrozenDictionary<uint, AdChannelDescriptor> channels;

    internal AdChannelCatalog(AdBinaryReference? root, AdBinaryReference? lookup, AdChannelDescriptor[] descriptors, bool complete)
    {
        MenuRoot = root;
        Lookup = lookup;
        Descriptors = Array.AsReadOnly(descriptors);
        IsComplete = complete;
        channels = descriptors.Where(d => d.Kind is AdChannelDescriptorKind.Standard or AdChannelDescriptorKind.Extended)
            .ToFrozenDictionary(d => d.Id);
    }

    public AdBinaryReference? MenuRoot { get; }
    public AdBinaryReference? Lookup { get; }
    public IReadOnlyList<AdChannelDescriptor> Descriptors { get; }
    public bool IsComplete { get; }
    public AdChannelDescriptor? Find(uint id) => channels.GetValueOrDefault(id);
    public string Label(uint id) => Find(id)?.Label ?? $"Channel {id}";
}

public sealed partial class Package
{
    const int ChannelDescriptorSize = 72;
    const int ChannelDescriptorCount = 558;
    const int LastStandardChannel = 229;
    const int UnusedStandardChannel = 201;
    const int SentinelSlot = 232;
    readonly ConcurrentDictionary<int, Lazy<AdChannelCatalog>> adChannelCatalogs = new();
    static readonly AdChannelCatalog EmptyChannelCatalog = new(null, null, [], false);

    /// <summary>Reads definitions for this payload only. Definitions grant no editing or preview capability.</summary>
    public AdChannelCatalog ReadAdChannelCatalog(int sdf)
    {
        if (!Blocks.Any(b => b.Sdf == sdf && b.Version == 173)) return EmptyChannelCatalog;
        return adChannelCatalogs.GetOrAdd(sdf, offset => new(() => ReadAdChannelCatalog(RenderGraph(offset)))).Value;
    }

    AdChannelCatalog ReadAdChannelCatalog(AdGraph g)
    {
        if (g.InPayloadPointer(g.RootReferenceSlot) is not int menu || g.Classes.GetValueOrDefault(menu) != "CMenu" ||
            menu > g.Size - 0x2a0 || g.InPayloadPointer(menu + 0x29c) is not int index ||
            !g.ArrayOk(index, SentinelSlot + 1, 4) || (index & 3) != 0)
            return EmptyChannelCatalog;

        // Every authenticated retail AD sample has eight intervening bytes between
        // the 558-record span and lookup. Confirm that geometry against the lookup.
        int end = index - 8;
        int first = end - ChannelDescriptorCount * ChannelDescriptorSize;
        if (first < 0) return EmptyChannelCatalog;

        (int Offset, uint Id, string Name)? Descriptor(int offset)
        {
            if (offset < first || offset >= end || (offset - first) % ChannelDescriptorSize != 0 ||
                g.InPayloadPointer(offset + 8) is not int target) return null;
            uint packed = g.Word(offset + 12);
            int length = (int)(packed >> 16);
            if ((packed & 0xffff) != 1 || length is < 2 or > 256 || target > g.Size - length ||
                target < index + 4 * (SentinelSlot + 1) && target + length > first) return null;
            for (int i = 0; i < length - 1; i++)
                if (data[g.Start + target + i] is < 32 or > 126) return null;
            if (data[g.Start + target + length - 1] != 0) return null;
            return (offset, g.Word(offset + 16), Encoding.ASCII.GetString(data, g.Start + target, length - 1));
        }

        (int Offset, uint Id, string Name)? Indexed(int slot) =>
            g.InPayloadPointer(slot) is int node ? Descriptor(node - 8) : null;

        if (Indexed(index) is not { Id: 0xfffffffe, Name: "Channels" } group ||
            Indexed(index + 4 * SentinelSlot) is not { Id: uint.MaxValue, Name: "(not a channel)" } sentinel)
            return EmptyChannelCatalog;

        var indexed = new Dictionary<int, int> { [group.Offset] = index, [sentinel.Offset] = index + 4 * SentinelSlot };
        for (int id = 0; id <= LastStandardChannel; id++)
        {
            if (id == UnusedStandardChannel) continue;
            int slot = index + 4 * (id + 1);
            if (Indexed(slot) is { } d && d.Id == (uint)id && g.Word(d.Offset + 0x24) == uint.MaxValue)
                indexed.Add(d.Offset, slot);
        }

        var physical = new List<(int Offset, uint Id, string Name)>(ChannelDescriptorCount);
        var extended = new HashSet<uint>();
        bool complete = indexed.Count == LastStandardChannel + 2 &&
            g.Word(index + 4 * (UnusedStandardChannel + 1)) == 0 && !g.Relocations.Contains(index + 4 * (UnusedStandardChannel + 1));
        int groups = 0;
        for (int offset = first; complete && offset < end; offset += ChannelDescriptorSize)
        {
            if (Descriptor(offset) is not { } d) { complete = false; break; }
            complete = d.Id switch
            {
                0xfffffffe => ++groups <= 63,
                uint.MaxValue => d.Offset == sentinel.Offset,
                < 4096 => indexed.ContainsKey(d.Offset),
                _ => extended.Add(d.Id)
            };
            physical.Add(d);
        }
        complete &= groups == 63 && extended.Count == 265;
        if (complete)
        {
            var nodes = physical.Select(d => d.Offset + 8).ToHashSet();
            complete = physical.Where(d => d.Id == 0xfffffffe).All(d =>
                !g.Relocations.Contains(d.Offset + 0x44) ||
                g.InPayloadPointer(d.Offset + 0x44) is int child && nodes.Contains(child));
        }
        if (!complete) physical = indexed.Keys.Order().Select(offset => Descriptor(offset)!.Value).ToList();

        var slots = physical.SelectMany(d => new[] { d.Offset + 4, d.Offset + 8, d.Offset + 0x44 })
            .Concat(indexed.Values).Append(menu + 0x29c).Append(g.RootReferenceSlot);
        var entries = g.RelocationEntries(slots);
        AdBinaryReference? Ref(int slot, bool raw = false) => BinaryReference(g, entries, slot, raw);
        return new(Ref(g.RootReferenceSlot), Ref(menu + 0x29c), physical.Select(d =>
        {
            int at = d.Offset;
            var kind = d.Id switch { 0xfffffffe => AdChannelDescriptorKind.Group, uint.MaxValue => AdChannelDescriptorKind.Sentinel,
                < 4096 => AdChannelDescriptorKind.Standard, _ => AdChannelDescriptorKind.Extended };
            return new AdChannelDescriptor(d.Id, d.Name, kind, g.Word(at + 0x14), g.Word(at + 0x18), g.Word(at + 0x1c),
                TransformFloat(g, at + 0x38), TransformFloat(g, at + 0x3c), at, g.Start + at,
                Hex(g.Start + at, ChannelDescriptorSize), indexed.TryGetValue(at, out int slot) ? Ref(slot) : null,
                Ref(at + 8)!, Ref(at + 4, raw: true), kind == AdChannelDescriptorKind.Group ? Ref(at + 0x44, raw: true) : null);
        }).ToArray(), complete);
    }
}
