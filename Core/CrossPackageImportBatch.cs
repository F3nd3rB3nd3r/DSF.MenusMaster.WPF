using System.Text.Json;

namespace DSF.MenusMaster.Core;

public sealed record CrossPackageRootChoice(int Sdf, int Page, int Object, string Name, string NewName);
public sealed record CrossPackageDependencyReview(int ImportedObjects, int ReusedSprites, int AddedSprites,
    int ReusedImages, int AddedImages, int ReusedTextures, IReadOnlyList<string> AddedTextures);

public sealed partial class Package
{
    public string BuildCrossPackageBatchStep(Package donor, string donorPath, int destinationSdf, int destinationPage,
        IReadOnlyList<CrossPackageRootChoice> roots, bool mergeDependencies)
    {
        CheckExternalDonor(donor);
        int block = Blocks.FindIndex(b => b.Sdf == destinationSdf && b.Version == 173);
        var target = Pages.SingleOrDefault(p => p.Sdf == destinationSdf && p.Offset == destinationPage && p.Version == 173);
        Need(block >= 0 && target != null && HasUniquePageName(target), "Choose an exactly named AD destination page.");
        Need(roots.Count is >= 1 and <= AtomicSequenceLimit, $"Select between 1 and {AtomicSequenceLimit} visual roots.");
        var taken = target.Objects.Select(o => o.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rows = new List<object>(roots.Count);
        foreach (var root in roots)
        {
            var source = donor.Pages.SingleOrDefault(p => p.Sdf == root.Sdf && p.Offset == root.Page && p.Version == 173);
            Need(source != null && source.Objects.Any(o => o.Offset == root.Object && o.Name == root.Name && o.Parent == null &&
                o.Class is "CObjectSprite" or "CObjectEmpty2D"), "Choose an exact static sprite or container root in the donor.");
            Need(root.NewName.Length is >= 1 and <= 112 && root.NewName.All(c => c >= 33 && c <= 126) && taken.Add(root.NewName),
                "Use distinct printable ASCII root names that are available on the destination page.");
            rows.Add(new { named = new
            {
                block, page = target.Name, op = mergeDependencies ? "crossPackageMergeV552" : "crossPackageTransferV550",
                donorPath, donorSha = donor.Sha256, sourceSdf = root.Sdf, sourcePage = root.Page,
                @object = root.Object, name = root.Name, newName = root.NewName
            } });
        }
        return JsonSerializer.Serialize(new { sequence = rows });
    }

    // Report the dependencies used by imported objects from the compiled revision.
    // Allocation identities are SDF-relative and survive texture-container growth.
    public CrossPackageDependencyReview ReviewCrossPackageBatch(Package candidate, int destinationSdf, int destinationPage)
    {
        var before = Pages.Single(p => p.Sdf == destinationSdf && p.Offset == destinationPage && p.Version == 173);
        int block = Blocks.FindIndex(b => b.Sdf == destinationSdf);
        var after = candidate.Pages.Single(p => p.Sdf == candidate.Blocks[block].Sdf && p.Offset == destinationPage && p.Name == before.Name);
        var oldObjects = before.Objects.Select(o => o.Offset).ToHashSet();
        var imported = after.Objects.Where(o => !oldObjects.Contains(o.Offset)).ToArray();
        var sprites = imported.Where(o => o.Class == "CObjectSprite").Select(o => o.Offset).ToHashSet();
        var resources = candidate.ReadSpriteResources(after.Sdf, destinationPage)
            .Where(r => r.Users.Any(u => u.Page == destinationPage && sprites.Contains(u.Object))).ToArray();
        var oldGraph = RenderGraph(destinationSdf);
        var newGraph = candidate.RenderGraph(after.Sdf);
        var images = resources.Select(r => RequiredPtr(newGraph, r.Resource + 0x2c)).Distinct().ToArray();
        var textures = resources.Select(r => r.Texture ?? throw new InvalidDataException("Imported sprite has no texture UID."))
            .Distinct(StringComparer.Ordinal).ToArray();
        var existingTextures = Textures.Select(t => t.Uid).ToHashSet(StringComparer.Ordinal);
        int reusedSprites = resources.Count(r => GraphKind(oldGraph, r.Resource) == "CResSprite");
        int reusedImages = images.Count(i => GraphKind(oldGraph, i) == "IResNode");
        var addedTextures = textures.Where(uid => !existingTextures.Contains(uid)).Order(StringComparer.Ordinal).ToArray();
        return new(imported.Length, reusedSprites, resources.Length - reusedSprites, reusedImages, images.Length - reusedImages,
            textures.Length - addedTextures.Length, addedTextures);
    }
}
