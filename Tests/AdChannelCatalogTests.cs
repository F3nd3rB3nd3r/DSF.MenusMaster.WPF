using System.Buffers.Binary;
using System.Globalization;
using System.Text.Json;
using DSF.MenusMaster.Core;
using Microsoft.VisualBasic.FileIO;

internal static class AdChannelCatalogTests
{
    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidDataException(message);
    }

    static IEnumerable<string[]> Csv(string path)
    {
        using var parser = new TextFieldParser(path);
        parser.SetDelimiters(",");
        parser.ReadFields();
        while (!parser.EndOfData) yield return parser.ReadFields()!;
    }

    static int HexInt(string value) => int.Parse(value.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    static uint Word(byte[] bytes, int at) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at, 4));
    static void Put(byte[] bytes, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(at, 4), value);

    static void CheckReference(byte[] bytes, int sdf, AdBinaryReference reference)
    {
        int size = (int)Word(bytes, sdf + 16);
        int? targetAddress = reference.RawTarget < size ? sdf + 20 + reference.Target : null;
        Check(reference.SlotFileOffset == sdf + 20 + reference.Slot && reference.TargetFileOffset == targetAddress &&
            Word(bytes, reference.SlotFileOffset) == reference.RawTarget && Word(bytes, reference.RelocationEntryFileOffset) == reference.Slot,
            $"Relocation provenance at SDF 0x{sdf:X}, slot 0x{reference.Slot:X}");
        int table = sdf + 20 + (int)Word(bytes, sdf + 16) + 20;
        int count = (int)Word(bytes, table - 16);
        Check(reference.RelocationEntryFileOffset >= table && reference.RelocationEntryFileOffset < table + count * 4,
            "Reference uses an actual footer relocation entry");
    }

    public static void Run(Func<string, string> locate, string root)
    {
        string study = Path.Combine(root, "Research", "MenusMasterStudio");
        string data = Path.Combine(study, "retail_channels");
        var descriptors = Csv(Path.Combine(data, "descriptor_occurrences.csv")).ToLookup(r => (r[0], HexInt(r[2])));
        var tracks = Csv(Path.Combine(data, "scene_tracks.csv"))
            .GroupBy(r => (r[0], HexInt(r[2]))).ToDictionary(group => group.Key,
                group => group.ToLookup(r => (HexInt(r[5]), HexInt(r[7]))));
        using var names = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "catalog.json")));
        var terminology = names.RootElement.GetProperty("channels").EnumerateArray().ToArray();
        int payloadCount = 0, trackCount = 0;
        foreach (var file in Csv(Path.Combine(data, "payload_inventory.csv")).GroupBy(r => r[0]))
        {
            string path = locate(file.Key);
            var bytes = File.ReadAllBytes(path);
            var package = Package.Parse(bytes);
            Check(package.Sha256 == file.First()[1] && package.IsAuthenticatedOriginal, "Research package identity " + file.Key);
            foreach (var payload in file)
            {
                int sdf = HexInt(payload[2]);
                var catalog = package.ReadAdChannelCatalog(sdf);
                Check(catalog.IsComplete && catalog.Descriptors.Count == 558 && catalog.MenuRoot?.Target == HexInt(payload[4]) &&
                    catalog.Lookup?.Target == HexInt(payload[5]), "Verified record span and lookup geometry " + file.Key);
                CheckReference(bytes, sdf, catalog.MenuRoot!);
                CheckReference(bytes, sdf, catalog.Lookup!);
                Check(catalog.Descriptors[0].Offset == HexInt(payload[6]) && catalog.Descriptors[^1].Offset + 72 == HexInt(payload[7]), "Physical descriptor bounds");
                var counts = catalog.Descriptors.ToLookup(d => d.Kind);
                Check(counts[AdChannelDescriptorKind.Standard].Count() == 229 && counts[AdChannelDescriptorKind.Extended].Count() == 265 &&
                    counts[AdChannelDescriptorKind.Group].Count() == 63 && counts[AdChannelDescriptorKind.Sentinel].Single().Lookup?.Slot == catalog.Lookup!.Target + 232 * 4,
                    "Catalog populations and sentinel slot");
                Check(catalog.Find(201) == null && Word(bytes, catalog.Lookup!.TargetFileOffset!.Value + 202 * 4) == 0 && catalog.Label(201) == "Channel 201",
                    "Unused channel and numeric fallback");
                foreach (var expected in terminology)
                {
                    var d = catalog.Find(expected.GetProperty("id").GetUInt32());
                    Check(d != null && d.Name == expected.GetProperty("name").GetString() && d.TypeWord == expected.GetProperty("type_word").GetUInt32(),
                        "Catalog name and serialized type correspondence");
                }
                var byOffset = catalog.Descriptors.ToDictionary(d => d.Offset);
                foreach (var row in descriptors[(file.Key, sdf)])
                {
                    var d = byOffset[HexInt(row[4])];
                    Check(d.EmbeddedNode == HexInt(row[6]) && d.FileOffset == HexInt(row[5]) && d.NameReference.Target == HexInt(row[12]) &&
                        Convert.ToHexString(bytes.AsSpan(d.FileOffset, 72)).Equals(d.RawHex, StringComparison.OrdinalIgnoreCase), "Descriptor provenance and bytes");
                    if (d.Lookup is { } lookup)
                    {
                        Check(lookup.Target == d.EmbeddedNode, "Embedded node pointer bias");
                        if (d.Kind == AdChannelDescriptorKind.Standard) Check(lookup.Slot == catalog.Lookup!.Target + 4 * (d.Id + 1), "Standard N+1 lookup");
                        CheckReference(bytes, sdf, lookup);
                    }
                    CheckReference(bytes, sdf, d.NameReference);
                    Check((d.RawGroupLink?.Target ?? -1) == (row[19].Length == 0 ? -1 : HexInt(row[19])) &&
                        (d.GroupChildLink?.Target ?? -1) == (row[24].Length == 0 ? -1 : HexInt(row[24])), "Separate raw group and child references");
                    if (d.RawGroupLink is { } group) CheckReference(bytes, sdf, group);
                    if (d.GroupChildLink is { } child) CheckReference(bytes, sdf, child);
                }

                var observed = tracks[(file.Key, sdf)];
                foreach (var scene in observed)
                {
                    var actual = package.ReadAdSceneTracks(sdf, scene.Key.Item1, scene.Key.Item2);
                    Check(actual.Count == scene.Count(), "Scene track inventory");
                    foreach (var (track, expected) in actual.Zip(scene))
                    {
                        var descriptor = catalog.Find(track.Channel);
                        Check(track.Offset == HexInt(expected[11]) && track.Object == HexInt(expected[9]) && track.ObjectClass == expected[10] &&
                            track.Channel == uint.Parse(expected[13], CultureInfo.InvariantCulture) && descriptor?.Name == expected[15] &&
                            track.Format == uint.Parse(expected[17], CultureInfo.InvariantCulture), "Serialized track matches independent traversal");
                        uint type = track.Format == 0 ? track.AnimatorClass switch
                        {
                            "CChannelAnimatorInt" => 5u, "CChannelAnimatorSingleValue" => 6u, "CChannelAnimatorString" => 7u, _ => 0u
                        } : track.Format;
                        Check(type == descriptor!.TypeWord, "Observed track/descriptor type agreement");
                        trackCount++;
                    }
                }
                payloadCount++;
            }
        }
        Check(payloadCount == 11 && trackCount == 61515, "Retail corpus coverage");
        Check(terminology.Count(d => d.GetProperty("historical_comparison").GetString() == "same_name") == 216 &&
            terminology.Count(d => d.GetProperty("historical_comparison").GetString() == "not_in_July_standard_registry") == 13,
            "July correspondence and AD additions");

        CheckSelectedFields(locate("GUI_FrontEnd(10).fchunk"), root);
        Console.WriteLine("PASS 11 retail AD catalogs, 61,515 scene tracks, malformed descriptor fallback, field provenance and corrected navigation");
    }

    static void CheckSelectedFields(string path, string root)
    {
        const int sdf = 0x131a020, page = 0x574aa4, button = 0x61e5d0;
        var bytes = File.ReadAllBytes(path);
        var package = Package.Parse(bytes);
        var catalog = package.ReadAdChannelCatalog(sdf);
        var d = catalog.Find(0)!;
        int lookup = d.Lookup!.SlotFileOffset, endName = d.NameReference.TargetFileOffset!.Value + d.Name.Length;
        var mutated = (byte[])bytes.Clone();
        foreach (var (offset, value) in new[] { (lookup, uint.MaxValue), (lookup, (uint)d.Offset), (d.FileOffset + 12, 0xffff0001u), (d.FileOffset + 8, (uint)bytes.Length) })
        {
            uint previous = Word(mutated, offset);
            Put(mutated, offset, value);
            var degraded = Package.Parse(mutated).ReadAdChannelCatalog(sdf);
            Check(!degraded.IsComplete && degraded.Find(0) == null && degraded.Label(0) == "Channel 0" && degraded.Find(1)?.Name == "2D Pos Y" &&
                degraded.Descriptors.All(r => r.Kind != AdChannelDescriptorKind.Extended), "Malformed field falls back without guessing a physical catalog");
            Put(mutated, offset, previous);
        }
        mutated[endName] = 65;
        Check(Package.Parse(mutated).ReadAdChannelCatalog(sdf).Find(0) == null, "Missing descriptor name terminator");
        mutated[endName] = 0;
        Put(mutated, catalog.Lookup!.SlotFileOffset, uint.MaxValue);
        Check(Package.Parse(mutated).ReadAdChannelCatalog(sdf).Descriptors.Count == 0 && package.ReadAdChannelCatalog(0).Descriptors.Count == 0,
            "Malformed menu/table edge and unknown SDF yield no labels");

        var audio = package.ReadAdSceneTrackInspection(sdf, 0x575bec, 0x5a13c0, 0x57064);
        Check(audio.Track.Channel == 34 && audio.Track.ObjectClass == "CObjectSprite" && audio.StaticValue is { Value: "410", Offset: 0x71d80 } &&
            audio.Record.FileOffset == 0x1371098 && catalog.Find(34)?.RangeHintB == 10, "Stock scale preserves value outside the descriptor hints");
        foreach (var reference in audio.Record.Path.Concat(audio.ObjectAndAnimatorRefs).Concat(audio.StaticValue!.Path).Distinct()) CheckReference(bytes, sdf, reference);
        Check(audio.ValueIncomingSlots.Contains(audio.Track.Offset + 8), "Static value ownership edge");

        var main = package.Pages.Single(p => p.Sdf == sdf && p.Offset == page);
        var timelineScenes = WorkspaceAnimation.Read(package, main);
        var timeline = timelineScenes.SelectMany(s => s.Tracks).ToArray();
        Check(timeline.Any(t => t.Track.Channel == 58 && t.ChannelLabel == "Blending Opacity · 58") &&
            timeline.Any(t => t.Definition != null && t.Editable == null), "Timeline terminology stays independent of edit capability");
        Check(!WorkspaceAnimation.AuthorableFloatChannels.Contains(217), "Registered text auto-scroll does not enable float authoring");

        var chapter = package.Pages.Single(p => p.Sdf == sdf && p.Name == "ChapterSelect");
        byte[] current = package.CompileDirectPageLink(sdf, page, button, "button4", chapter.Offset);
        var inspected = Package.Parse(current).ReadAdNavigationInspection(sdf, page, button)!;
        Check(inspected.LengthMatches && inspected.Destination.Value == "ChapterSelect" && inspected.LengthWord.RawHex == "01000e00", "Current retarget emits exact packed length");
        int targetSlot = inspected.Destination.Path.Single().SlotFileOffset;
        Check(bytes.AsSpan(0, targetSlot).SequenceEqual(current.AsSpan(0, targetSlot)) &&
            bytes.AsSpan(targetSlot + 8).SequenceEqual(current.AsSpan(targetSlot + 8)), "Retarget preserves unrelated bytes");

        var old = package.ReplayProjectJournal(File.ReadAllText(Path.Combine(root, "Tests", "fixtures", "chapterselect-project.json")));
        Check(old.Sha256 == "c294d5be2677fcf84779eccb9d52df04a1fc9d65d53a0ddedae005e84713b8bd", "Historical generated fixture identity");
        var historical = Package.Parse(old.Bytes);
        var stale = historical.ReadAdNavigationInspection(sdf, page, 0x698080)!;
        Check(!stale.LengthMatches && stale.LengthWord.RawHex == "01000c00", "Historical stale destination remains visible and unmodified");
        var obj = historical.ReadAdObjectInspection(sdf, page, 0x6986a4);
        Check(obj.BaseValues.Any(f => f.Channel == 0 && f.Offset == 0x698848 && f.RawHex == "d122db3e") &&
            obj.ResetValues.Any(f => f.Channel == 0) &&
            obj.ResourceValues.Any(f => f.Name == "Stored text" && f.Offset == 0x699bdc && f.Value == "CHAPTER SELECT") &&
            obj.ResourceValues.Any(f => f.Name == "Font resource") && obj.ResourceConsumers.Single().Object == 0x6986a4 &&
            obj.DirectButtonConsumers.Single().Visual is { Slot: 0x69808c, Target: 0x6986a4 },
            "Generated button object's transform, reset, text, font, private consumer and native owner");
        CheckReference(old.Bytes, sdf, obj.DirectButtonConsumers.Single().Visual);
        foreach (var field in obj.BaseValues.Concat(obj.ResetValues).Concat(obj.ResourceValues))
        {
            Check(field.FileOffset == sdf + 20 + field.Offset, "Field absolute address");
            foreach (var reference in field.Path) CheckReference(old.Bytes, sdf, reference);
        }
        var animated = timeline.First(t => t.Track.Keys.Count > 0);
        var scene = timelineScenes.Single(s => s.Tracks.Any(t => t.Track.Offset == animated.Track.Offset));
        var animation = package.ReadAdSceneTrackInspection(sdf, page, scene.Scene.Offset, animated.Track.Offset);
        Check(animation.AnimationFields.Count == 2 && animation.AnimationFields[1].SerializedClass is "CKeyFloat" or "CKeyInteger" &&
            float.Parse(animation.AnimationFields[1].Value!, CultureInfo.InvariantCulture) == animated.Track.Keys[0].Value,
            "Animator inspection traces the envelope and the decoded first key");
        foreach (var reference in animation.AnimationFields.SelectMany(t => t.Path).Distinct()) CheckReference(bytes, sdf, reference);
        var shared = package.ReadAllSpriteResources(sdf).First(r => r.Texture != null && r.Users.Length > 1);
        var use = shared.Users[0];
        var sharedFields = package.ReadAdObjectInspection(sdf, use.Page, use.Object);
        Check(sharedFields.ResourceConsumers.Select(c => (c.Page, c.Object)).ToHashSet().IsSupersetOf(shared.Users.Select(c => (c.Page, c.Object))) &&
            sharedFields.ResourceValues.Any(f => f.Name == "Still-image texture UID" && f.Value == shared.Texture),
            "Shared sprite consumers and still-image dependency");
        CheckRetainedCatalog(package, historical);
    }

    internal static void CheckRetainedCatalog(Package source, Package result)
    {
        Check(source.Blocks.Count == result.Blocks.Count, "Preserved SDF block count");
        foreach (var (before, after) in source.Blocks.Zip(result.Blocks))
        {
            if (before.Version != 173) continue;
            var a = source.ReadAdChannelCatalog(before.Sdf);
            var b = result.ReadAdChannelCatalog(after.Sdf);
            Check(a.IsComplete && b.IsComplete && a.Descriptors.Count == b.Descriptors.Count && a.Descriptors.Zip(b.Descriptors).All(pair =>
                pair.First.Offset == pair.Second.Offset && pair.First.Id == pair.Second.Id && pair.First.Name == pair.Second.Name && pair.First.RawHex == pair.Second.RawHex &&
                pair.Second.FileOffset - pair.First.FileOffset == after.Sdf - before.Sdf), "Generated FCHUNK preserves descriptors and their repacked file addresses");
        }
    }
}
