using System.Globalization;

namespace DSF.MenusMaster.Core;

// Slot and target offsets are relative to the SDF payload. Footer entries and
// file offsets address the current package revision.
public sealed record AdBinaryReference(int Slot, int SlotFileOffset, int RelocationEntryFileOffset,
    int Target, int? TargetFileOffset, string? TargetClass)
{
    public uint RawTarget => unchecked((uint)Target);
}
public sealed record AdInspectedField(string Name, uint? Channel, string Type, string? SerializedClass,
    int Record, int FieldOffset, int FileOffset, string RawHex, string? Value, IReadOnlyList<AdBinaryReference> Path)
{
    public int Offset => Record + FieldOffset;
}
public sealed record AdResourceConsumer(int Page, string PageName, int Object, string Name, string Class);
public sealed record AdButtonResourceConsumer(int Page, string PageName, string ButtonName, string ButtonClass, AdBinaryReference Visual);
public sealed record AdObjectInspection(IReadOnlyList<AdInspectedField> BaseValues, IReadOnlyList<AdInspectedField> ResetValues,
    IReadOnlyList<AdInspectedField> ResourceValues, IReadOnlyList<AdResourceConsumer> ResourceConsumers,
    IReadOnlyList<AdButtonResourceConsumer> DirectButtonConsumers);
public sealed record AdNavigationInspection(AdInspectedField Destination, AdInspectedField LengthWord, bool LengthMatches);
public sealed record AdSceneTrackRecord(int Member, int Object, string? ObjectClass, int Offset, uint Channel, uint Format, string? AnimatorClass);
public sealed record AdSceneTrackInspection(AdSceneTrackRecord Track, AdInspectedField Record, AdInspectedField? StaticValue,
    IReadOnlyList<AdBinaryReference> ObjectAndAnimatorRefs, IReadOnlyList<int> ValueIncomingSlots,
    IReadOnlyList<AdInspectedField> AnimationFields);

public sealed partial class Package
{
    static AdBinaryReference? BinaryReference(AdGraph g, Dictionary<int, int> entries, int slot, bool raw = false)
    {
        if (!entries.TryGetValue(slot, out int entry)) return null;
        if (g.InPayloadPointer(slot) is int target)
            return new(slot, g.Start + slot, entry, target, g.Start + target, g.Classes.GetValueOrDefault(target));
        return raw ? new(slot, g.Start + slot, entry, unchecked((int)g.Word(slot)), null, null) : null;
    }

    AdInspectedField InspectedField(AdGraph g, string name, uint? channel, string type, int record, int field,
        int length, string? value, string? serializedClass, Dictionary<int, int> entries, params int[] slots)
    {
        int offset = record + field;
        Need(g.ArrayOk(offset, length, 1), "Inspection field outside payload");
        var path = slots.Select(slot => BinaryReference(g, entries, slot))
            .Select(reference => reference ?? throw new InvalidDataException("Invalid inspection reference")).ToArray();
        return new(name, channel, type, serializedClass, record, field, g.Start + offset,
            Hex(g.Start + offset, length), value, Array.AsReadOnly(path));
    }

    static string FloatText(AdGraph g, int offset) => TransformFloat(g, offset).ToString("R", CultureInfo.InvariantCulture);

    public AdObjectInspection ReadAdObjectInspection(int sdf, int page, int obj)
    {
        var p = Pages.Single(x => x.Sdf == sdf && x.Offset == page && x.Version == 173);
        var o = p.Objects.Single(x => x.Offset == obj);
        var g = RenderGraph(sdf);
        var fields = new List<(string Name, uint Channel, int Record, int Field, int? Slot)>();
        var resets = new List<(uint Channel, int Value, int[] Path)>();
        var baseValues = new List<AdInspectedField>();
        var resetValues = new List<AdInspectedField>();
        var resourceValues = new List<AdInspectedField>();
        var consumers = new List<AdResourceConsumer>();

        void Pair(int slot, string type, int field, uint first, string name)
        {
            if (g.InPayloadPointer(slot) is int record && g.Classes.GetValueOrDefault(record) == type && g.ArrayOk(record, field + 8, 1))
            {
                fields.Add(($"{name} X", first, record, field, slot));
                fields.Add(($"{name} Y", first + 1, record, field + 4, slot));
            }
        }

        if (Is2D(o))
        {
            Pair(obj + 0x7c, "CMatrix2D", 0x1c, 0, "Position");
            Pair(obj + 0x80, "CMatrix2D", 0x1c, 4, "Anchor");
            Pair(obj + 0x94, "CSizeBase2D<1>", 4, 34, "Scale");
            if (o.Class != "CObjectEmpty2D") Pair(obj + (o.Class == "CObjectText" ? 0xd0 : 0xc0), "CSizeBase2D<0>", 4, 2, "Size");
            fields.Add(("Rotation (radians)", 25, obj, 0x98, null));
        }

        // Scope reset values to the established float fields and preserve every
        // matching occurrence. The list slots are kept in the traversal path.
        if (fields.Count > 0 && g.InPayloadPointer(page + 0x11c) is int savedHead)
        {
            var saved = GraphChain(g, g.Ptr(savedHead), 4, 8);
            for (int i = 0; i < saved.Count; i++)
            {
                int node = saved[i];
                if (g.InPayloadPointer(node) is not int record || !g.ArrayOk(record, 12, 1) || g.InPayloadPointer(record + 8) != obj) continue;
                var channels = GraphChain(g, g.Ptr(record), 8, 12);
                for (int j = 0; j < channels.Count; j++)
                {
                    int channel = channels[j];
                    uint id = g.Word(channel);
                    if (id is 0 or 1 or 4 or 5 or 25 && fields.Any(f => f.Channel == id) &&
                        g.InPayloadPointer(channel + 4) is int value && IsInspectionScalar(g, value))
                        resets.Add((id, value, [page + 0x11c, i == 0 ? savedHead : saved[i - 1] + 4,
                            node, j == 0 ? record : channels[j - 1] + 8, channel + 4]));
                }
            }
        }

        static int? ResourceSlot(MenuObject candidate) => candidate.Class switch
        {
            "CObjectText" or "CObjectSprite" or "CObjectMesh2D" => candidate.Offset + 0xbc,
            "CObjectText3D" or "CObjectSprite3D" => candidate.Offset + 0x104,
            _ => null
        };
        int? resourceSlot = ResourceSlot(o);
        int? nodeRef = resourceSlot is int slot ? g.InPayloadPointer(slot) : null;
        int? resource = nodeRef is int n && g.Classes.GetValueOrDefault(n) == "IResNode" ? g.InPayloadPointer(n + 0x1c) : null;
        string? kind = resource is int r ? g.Classes.GetValueOrDefault(r) : null;
        var resourcePath = new List<int>();
        int[] texturePath = [];
        int[] fontPath = [];
        int? imageUid = null;
        string? fontName = null;
        if (kind is "CResText" or "CResSprite" or "CResMesh2D")
        {
            resourcePath.AddRange([resourceSlot!.Value, nodeRef!.Value + 0x1c]);
            if (kind == "CResText" && o.StoredText != null && g.InPayloadPointer(resource!.Value + 0x34) is int)
                resourcePath.Add(resource.Value + 0x34);
            foreach (var other in Pages.Where(x => x.Sdf == sdf))
                foreach (var candidate in other.Objects)
                    if (ResourceSlot(candidate) is int binding && g.InPayloadPointer(binding) is int resourceNode &&
                        g.Classes.GetValueOrDefault(resourceNode) == "IResNode" && g.InPayloadPointer(resourceNode + 0x1c) == resource)
                        consumers.Add(new(other.Offset, other.Name, candidate.Offset, candidate.Name, candidate.Class));
            if (kind == "CResSprite" && g.InPayloadPointer(resource!.Value + 0x2c) is int imageNode &&
                g.Classes.GetValueOrDefault(imageNode) == "IResNode" && g.InPayloadPointer(imageNode + 0x1c) is int image &&
                g.Classes.GetValueOrDefault(image) == "CResStillImage" && g.InPayloadPointer(image + 0x10) is int uid && g.ArrayOk(uid, 8, 1))
            {
                imageUid = uid;
                texturePath = [..resourcePath, resource.Value + 0x2c, imageNode + 0x1c, image + 0x10];
            }
            int? fontSlot = o.Class switch { "CObjectText" => obj + 0xc0, "CObjectText3D" => obj + 0x108, _ => null };
            if (fontSlot is int fs && g.InPayloadPointer(fs) is int fontNode && g.Classes.GetValueOrDefault(fontNode) == "IResNode" &&
                g.InPayloadPointer(fontNode + 0x1c) is int font && g.Classes.GetValueOrDefault(font) == "CResFont" &&
                g.InPayloadPointer(fontNode + 4) is int name)
            {
                fontName = g.Name(name);
                fontPath = [fs, fontNode + 0x1c];
            }
        }

        var directButtons = new List<(AdResourceConsumer Consumer, int Button, string Name, string Class)>();
        foreach (var group in consumers.GroupBy(c => c.Page))
        {
            var byObject = group.ToDictionary(c => c.Object);
            var owner = Pages.Single(x => x.Sdf == sdf && x.Offset == group.Key);
            foreach (var button in RegisteredButtons(owner, g))
                if (g.InPayloadPointer(button.Button + 0x0c) is int visual && byObject.TryGetValue(visual, out var consumer) &&
                    g.InPayloadPointer(button.Button + 4) is int name)
                    directButtons.Add((consumer, button.Button, g.Name(name), g.Classes[button.Button]));
        }
        var entries = g.RelocationEntries(fields.Where(f => f.Slot.HasValue).Select(f => f.Slot!.Value)
            .Concat(resets.SelectMany(x => x.Path)).Concat(resourcePath).Concat(texturePath).Concat(fontPath)
            .Concat(directButtons.Select(b => b.Button + 0x0c)));
        foreach (var f in fields.Where(f => IsInspectionScalar(g, f.Record + f.Field)))
            baseValues.Add(InspectedField(g, f.Name, f.Channel, "Float32", f.Record, f.Field, 4,
                FloatText(g, f.Record + f.Field), g.Classes.GetValueOrDefault(f.Record), entries, f.Slot is int s ? [s] : []));
        foreach (var reset in resets)
            resetValues.Add(InspectedField(g, fields.First(f => f.Channel == reset.Channel).Name, reset.Channel, "Float32",
                reset.Value, 0, 4, FloatText(g, reset.Value), null, entries, reset.Path));

        if (resourcePath.Count >= 2 && resource is int a)
        {
            var binding = BinaryReference(g, entries, resourcePath[0])!;
            resourceValues.Add(InspectedField(g, "Resource node", null, "Reference", obj, binding.Slot - obj, 4,
                $"0x{binding.Target:X}", o.Class, entries, resourcePath[0]));
            resourceValues.Add(InspectedField(g, "Typed resource", null, "Reference", nodeRef!.Value, 0x1c, 4,
                $"0x{a:X} · {kind}", "IResNode", entries, resourcePath[0], resourcePath[1]));
            if (kind == "CResText" && resourcePath.Count == 3 && o.StoredText is string text)
            {
                int buffer = g.InPayloadPointer(a + 0x34)!.Value;
                int stride = g.Word(a + 0x2c) == 1 ? 2 : 1;
                resourceValues.Add(InspectedField(g, "Stored text", null, stride == 2 ? "UTF-16LE" : "Windows-1252",
                    buffer, 0, (text.Length + 1) * stride, text, null, entries, resourcePath.ToArray()));
            }
            if (kind == "CResSprite" && g.ArrayOk(a, 0x50, 1) && Enumerable.Range(0, 8).All(i => IsInspectionScalar(g, a + 0x30 + 4 * i)))
                for (int i = 0; i < 8; i++)
                    resourceValues.Add(InspectedField(g, $"UV corner {i / 2 + 1} {(i % 2 == 0 ? "U" : "V")}", null, "Float32",
                        a, 0x30 + 4 * i, 4, FloatText(g, a + 0x30 + 4 * i), kind, entries, resourcePath.ToArray()));
        }

        if (imageUid is int imageOffset)
            resourceValues.Add(InspectedField(g, "Still-image texture UID", null, "UID", imageOffset, 0, 8,
                Hex(g.Start + imageOffset, 8), null, entries, texturePath));
        if (fontPath.Length == 2)
            resourceValues.Add(InspectedField(g, "Font resource", null, "Reference", fontPath[1] - 0x1c, 0x1c, 4,
                fontName, "IResNode", entries, fontPath));
        return new(baseValues.AsReadOnly(), resetValues.AsReadOnly(), resourceValues.AsReadOnly(), consumers.AsReadOnly(),
            Array.AsReadOnly(directButtons.Select(b => new AdButtonResourceConsumer(b.Consumer.Page, b.Consumer.PageName, b.Name,
                b.Class, BinaryReference(g, entries, b.Button + 0x0c)!)).ToArray()));
    }

    static bool IsInspectionScalar(AdGraph g, int offset) => g.ArrayOk(offset, 4, 1) &&
        !g.Relocations.Contains(offset) && !g.Classes.ContainsKey(offset);

    public AdNavigationInspection? ReadAdNavigationInspection(int sdf, int page, int button)
    {
        var p = Pages.Single(x => x.Sdf == sdf && x.Offset == page && x.Version == 173);
        var g = RenderGraph(sdf);
        var link = DirectLinks(p, g).Single(x => x.Button == button);
        int reference = button + 0xc4, length = button + 0xc8;
        if (link.Reference < 0 || !IsInspectionScalar(g, length)) return null;
        var entries = g.RelocationEntries([reference]);
        uint word = g.Word(length);
        return new(
            InspectedField(g, "Destination", null, "ASCII", link.Reference, 0, link.Destination.Length + 1,
                link.Destination, null, entries, reference),
            InspectedField(g, "Destination length metadata", null, "UInt32", button, 0xc8, 4,
                $"0x{word:X8}", "CbuttonPage", entries),
            word == ((uint)(link.Destination.Length + 1) << 16 | 1u));
    }

    static IEnumerable<(AdSceneTrackRecord Track, int MemberSlot, int TrackSlot)> SceneTrackRecords(AdGraph g, int scene)
    {
        int memberSlot = scene + 0x40;
        foreach (int member in GraphChain(g, g.Ptr(memberSlot), 12, 16))
        {
            int obj = RequiredPtr(g, member + 4), trackSlot = member + 8;
            foreach (int track in GraphChain(g, g.Ptr(trackSlot), 20, 24))
            {
                string? animator = g.InPayloadPointer(track + 4) is int a ? g.Classes.GetValueOrDefault(a) : null;
                yield return (new(member, obj, g.Classes.GetValueOrDefault(obj), track, g.Word(track + 12), g.Word(track + 16), animator), memberSlot, trackSlot);
                trackSlot = track + 20;
            }
            memberSlot = member + 12;
        }
    }

    public IReadOnlyList<AdSceneTrackRecord> ReadAdSceneTracks(int sdf, int page, int scene)
    {
        var p = Pages.Single(x => x.Sdf == sdf && x.Offset == page && x.Version == 173);
        var g = RenderGraph(sdf);
        Need(PageScenes(g, p).Contains(scene), "Scene is outside this page");
        return SceneTrackRecords(g, scene).Select(r => r.Track).ToArray();
    }

    public AdSceneTrackInspection ReadAdSceneTrackInspection(int sdf, int page, int scene, int track)
    {
        var p = Pages.Single(x => x.Sdf == sdf && x.Offset == page && x.Version == 173);
        var g = RenderGraph(sdf);
        var scenes = PageScenes(g, p);
        int sceneIndex = scenes.IndexOf(scene);
        Need(sceneIndex >= 0, "Scene is outside this page");
        int groupSlot = page + 0xc4, group = RequiredPtr(g, groupSlot);
        int sceneSlot = sceneIndex == 0 ? group + 0x0c : scenes[sceneIndex - 1] + 0x28;
        var row = SceneTrackRecords(g, scene).Single(r => r.Track.Offset == track);
        int[] path = [groupSlot, sceneSlot, row.MemberSlot, row.TrackSlot];
        int[] edges = [row.Track.Member + 4, track + 4, track + 8];
        int[] envelopePath = [];
        int? envelope = null, firstKey = null;
        string? envelopeClass = row.Track.AnimatorClass switch
        {
            "CChannelAnimatorSingleValue" => "CAnimEnvelopeFloat",
            "CChannelAnimatorInt" => "CAnimEnvelopeInteger",
            "CChannelAnimatorString" => "CAnimEnvelopeString",
            _ => null
        };
        if (row.Track.Format == 0 && envelopeClass != null && g.InPayloadPointer(track + 4) is int animator &&
            g.InPayloadPointer(animator + 0x14) is int holder && g.InPayloadPointer(holder + 0x0c) is int env &&
            g.Classes.GetValueOrDefault(env) == envelopeClass && g.ArrayOk(env, 24, 1))
        {
            envelope = env;
            envelopePath = [..path, track + 4, animator + 0x14, holder + 0x0c];
            if (g.InPayloadPointer(env + 4) is int key) firstKey = key;
        }
        var entries = g.RelocationEntries(path.Concat(edges).Concat(envelopePath).Concat(envelope is int e ? [e + 4] : []));
        var references = edges.Select(slot => BinaryReference(g, entries, slot)).OfType<AdBinaryReference>().ToArray();
        var record = InspectedField(g, "Scene track", row.Track.Channel, "Track", track, 0, 24,
            $"Format word {row.Track.Format}", g.Classes.GetValueOrDefault(track), entries, path);
        AdInspectedField? value = null;
        int[] incoming = [];
        if (g.InPayloadPointer(track + 8) is int a && !g.Relocations.Contains(track + 4) && g.Word(track + 4) == 0)
        {
            incoming = g.Incoming.GetValueOrDefault(a)?.Order().ToArray() ?? [];
            if (row.Track.Format is 5 or 6 && IsInspectionScalar(g, a))
            {
                bool integer = row.Track.Format == 5;
                string decoded = integer ? unchecked((int)g.Word(a)).ToString(CultureInfo.InvariantCulture) : FloatText(g, a);
                value = InspectedField(g, "Static value", row.Track.Channel, integer ? "Int32" : "Float32", a, 0, 4,
                    decoded, null, entries, [..path, track + 8]);
            }
        }
        var animation = new List<AdInspectedField>();
        if (envelope is int envelopeOffset)
        {
            animation.Add(InspectedField(g, "Animation envelope", row.Track.Channel, "Envelope", envelopeOffset, 0, 24,
                $"{g.Word(envelopeOffset + 0x0c)} keys · pre {g.Word(envelopeOffset + 0x10)} · post {g.Word(envelopeOffset + 0x14)}",
                envelopeClass, entries, envelopePath));
            if (firstKey is int key && g.Classes.GetValueOrDefault(key) is "CKeyFloat" or "CKeyInteger" &&
                IsInspectionScalar(g, key + 0x18))
            {
                string keyClass = g.Classes[key];
                bool integer = keyClass == "CKeyInteger";
                if (envelopeClass == (integer ? "CAnimEnvelopeInteger" : "CAnimEnvelopeFloat"))
                    animation.Add(InspectedField(g, "First key value", row.Track.Channel, integer ? "Int32" : "Float32", key, 0x18, 4,
                        integer ? unchecked((int)g.Word(key + 0x18)).ToString(CultureInfo.InvariantCulture) : FloatText(g, key + 0x18),
                        keyClass, entries, [..envelopePath, envelopeOffset + 4]));
            }
        }
        return new(row.Track, record, value, Array.AsReadOnly(references), Array.AsReadOnly(incoming), animation.AsReadOnly());
    }
}
